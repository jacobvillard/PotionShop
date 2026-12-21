using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// The journal (J), the enchantments (L) and the window that explains a station the first time it is touched.
/// All three are drawn on the Potiondex canvas with its frame, squares and scale.
/// </summary>
[DefaultExecutionOrder(100)]
internal sealed class ShopMenus : MonoBehaviour
{
    private enum Page { Closed, Journal, Enchantments, Lesson, Bones, Story, Credits }
    private enum Tab { People, Stations, Places }

    private static readonly Color Ink = new Color(.94f, .9f, 1f);
    private static readonly Color Heading = new Color(.72f, .58f, .9f);
    private static readonly Color NodeOpen = new Color(.19f, .13f, .27f), NodeLocked = new Color(.075f, .055f, .1f);
    private const string Quiet = "<color=#A89BBB>", Gold = "<color=#FFC85A>";

    private static ShopMenus instance;

    private PauseMenu pause;
    private PotiondexController codex;
    private PlayerInteraction player;
    private PlayerController movement;
    private UncleNote will;
    private RectTransform journal, journalArea, enchantments, lesson, lessonBody, bones, bonesBody, story, storyBody, credits, creditsRoll;
    private Action storyClosed;
    // Liquid Fate's choice cannot be waved away with Escape: the bottle is already drunk.
    private bool storyLocked;
    private GhostTable ghostTable;
    private BonesGame round;
    private string roundNote;
    private bool ghostsThrowing;
    private TMP_Text renown;
    private readonly List<Button> tabs = new List<Button>();
    private EnchantmentTree tree;
    private VideoPlayer video;
    private RenderTexture videoFrame;
    private Page page;
    private Tab tab;
    private string selectedEntry;
    private bool movementWasEnabled;
    private int openedFrame;

    internal static bool IsOpen => instance != null && instance.page != Page.Closed;

    internal void Initialize(PauseMenu owner)
    {
        instance = this;
        pause = owner;
        codex = FindAnyObjectByType<PotiondexController>();
        player = FindAnyObjectByType<PlayerInteraction>();
        will = FindAnyObjectByType<UncleNote>();
        if (codex == null || !codex.enabled)
        {
            Debug.LogError("The journal and enchantments need the Potiondex canvas.", this);
            enabled = false;
            return;
        }

        journal = codex.CreateCompanion("Journal", "JOURNAL", "CLOSE JOURNAL", () => Show(Page.Closed), out journalArea);
        for (int i = 0; i < 3; i++)
        {
            Tab target = (Tab)i;
            tabs.Add(AddButton(journal, target.ToString(), new Rect(520 + i * 240, -50, 220, 52), () => OpenTab(target), 24));
        }

        enchantments = codex.CreateCompanion("Enchantments", "ENCHANTMENTS", "CLOSE ENCHANTMENTS", () => Show(Page.Closed), out RectTransform treeArea);
        renown = Label(enchantments, string.Empty, new Rect(700, -58, 760, 44), 24);
        tree = treeArea.gameObject.AddComponent<EnchantmentTree>();
        tree.Build(codex, treeArea, codex.BuildTooltip(enchantments));

        Image window = PotiondexController.NewImage("Station lesson", journal.parent);
        lesson = window.rectTransform;
        lesson.SetSiblingIndex(enchantments.GetSiblingIndex() + 1);
        lesson.sizeDelta = new Vector2(1080, 640);
        codex.StyleCompanionPanel(window);
        Color solid = window.color;
        solid.a = .97f;
        window.color = solid;

        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = true;
        video.audioOutputMode = VideoAudioOutputMode.None;
        video.renderMode = VideoRenderMode.RenderTexture;
        // The shop is paused while a menu is open.
        video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        videoFrame = new RenderTexture(640, 400, 0);
        video.targetTexture = videoFrame;

        Image table = PotiondexController.NewImage("Ghost table", journal.parent);
        bones = table.rectTransform;
        bones.SetSiblingIndex(lesson.GetSiblingIndex() + 1);
        bones.sizeDelta = new Vector2(1080, 700);
        codex.StyleCompanionPanel(table);
        table.color = solid;

        Image storyWindow = PotiondexController.NewImage("Story", journal.parent);
        story = storyWindow.rectTransform;
        story.SetSiblingIndex(bones.GetSiblingIndex() + 1);
        story.sizeDelta = new Vector2(1080, 680);
        codex.StyleCompanionPanel(storyWindow);
        storyWindow.color = solid;

        // The credits cover the whole screen in the night colour of the Potiondex.
        Image curtain = PotiondexController.NewImage("Credits", journal.parent);
        credits = curtain.rectTransform;
        credits.SetSiblingIndex(story.GetSiblingIndex() + 1);
        PotiondexController.Stretch(credits, 0f);
        curtain.color = new Color(.03f, .02f, .05f, 1f);
        var mask = credits.gameObject.AddComponent<RectMask2D>();
        mask.padding = Vector4.zero;

        foreach (RectTransform panel in Panels) panel.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        foreach (RectTransform panel in Panels)
            if (panel != null) Destroy(panel.gameObject);
        if (videoFrame != null) videoFrame.Release();
    }

    private RectTransform[] Panels => new[] { journal, enchantments, lesson, bones, story, credits };

    internal static void ShowLesson(StationInfo station)
    {
        if (instance == null || !instance.enabled) return;
        instance.BuildLesson(station);
        instance.Show(Page.Lesson);
    }

    internal static void Close()
    {
        if (IsOpen) instance.Show(Page.Closed);
    }

    internal static void OpenJournal(int tab)
    {
        instance.Show(Page.Journal);
        instance.OpenTab((Tab)tab);
    }

    internal static void OpenEnchantments() => instance.Show(Page.Enchantments);

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || Time.frameCount == openedFrame) return;

        if (page != Page.Closed && !(page == Page.Story && storyLocked) && (keyboard.escapeKey.wasPressedThisFrame ||
            page == Page.Lesson && (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)))
        {
            Show(Page.Closed);
            return;
        }

        if (page is Page.Lesson or Page.Bones or Page.Story or Page.Credits || page == Page.Closed &&
            (pause.IsOpen || pause.HasExternalMenu || MortarStation.IsAnyActive || SkillCheck.BlocksPause ||
             (player != null && player.IsReadingNote)))
            return;

        if (keyboard.jKey.wasPressedThisFrame) Show(page == Page.Journal ? Page.Closed : Page.Journal);
        else if (keyboard.lKey.wasPressedThisFrame) Show(page == Page.Enchantments ? Page.Closed : Page.Enchantments);
    }

    private void Show(Page next)
    {
        bool wasOpen = page != Page.Closed, open = next != Page.Closed;
        page = next;
        openedFrame = Time.frameCount;
        journal.gameObject.SetActive(page == Page.Journal);
        enchantments.gameObject.SetActive(page == Page.Enchantments);
        lesson.gameObject.SetActive(page == Page.Lesson);
        bones.gameObject.SetActive(page == Page.Bones);
        story.gameObject.SetActive(page == Page.Story);
        credits.gameObject.SetActive(page == Page.Credits);
        if (page is not (Page.Bones or Page.Credits)) StopAllCoroutines();
        if (page != Page.Story && storyClosed != null)
        {
            Action closed = storyClosed;
            storyClosed = null;
            closed();
        }
        if (page != Page.Credits && creditsRoll != null)
        {
            Destroy(creditsRoll.gameObject);
            creditsRoll = null;
        }
        if (page != Page.Lesson) video.Stop();

        if (open != wasOpen)
        {
            pause.SetExternalMenuCursor(open);
            movement = PlayerController.Instance;
            if (open && movement != null) movementWasEnabled = movement.enabled;
            if (movement != null) movement.enabled = !open && movementWasEnabled;
        }

        if (page == Page.Journal) OpenTab(tab);
        if (page == Page.Enchantments) RefreshEnchantments(true);
        if (open) PlaytestLog.Event("Menu", page.ToString());
    }

    private void RefreshEnchantments(bool resetView)
    {
        int next = EnchantmentCatalog.All.Where(item => !item.IsApplied && !item.CanApply).Select(item => item.Renown)
            .Where(needed => needed > ShopProgress.Renown).DefaultIfEmpty(0).Min();
        renown.text = $"Renown {ShopProgress.Renown}" + (next > 0 ? $"   {Quiet}next enchantment at {next}</color>" : string.Empty);
        tree.Refresh(resetView);
    }

    // Journal

    private void OpenTab(Tab next)
    {
        if (tab != next) selectedEntry = null;
        tab = next;
        for (int i = 0; i < tabs.Count; i++) tabs[i].interactable = i != (int)tab;
        video.Stop();

        foreach (Transform child in journalArea)
            if (child.name is "List" or "Entry")
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

        (string Id, string Name, bool Known)[] entries = tab switch
        {
            Tab.People => PeopleEntries().ToArray(),
            Tab.Stations => StationGuide.All.Select(station => (station.Id, station.Name, StationGuide.IsLearned(station.Id))).ToArray(),
            _ => WorldCatalog.All.Select(world => (world.Id, world.Name, world.IsOpen)).ToArray()
        };

        RectTransform list = PotiondexController.NewRect("List", journalArea);
        Place(list, new Rect(36, -34, 400, 740));
        for (int i = 0; i < entries.Length; i++)
        {
            (string id, string name, bool known) = entries[i];
            string unknown = tab == Tab.Stations ? "Not tried yet" : "Not found yet";
            Button button = AddButton(list, known ? name : $"{Quiet}{unknown}</color>", new Rect(0, -i * 56, 400, 48), () => OpenEntry(id), 22);
            button.name = id;
            button.interactable = known;
        }

        string first = entries.FirstOrDefault(entry => entry.Known).Id;
        OpenEntry(entries.Any(entry => entry.Known && entry.Id == selectedEntry) ? selectedEntry : first);
    }

    private static IEnumerable<(string, string, bool)> PeopleEntries()
    {
        yield return ("alderwick", "Uncle Alderwick", ShopProgress.Has(ShopProgress.Will));
        foreach (CustomerStory story in CustomerStories.Load().customers)
        {
            CustomerRequest waiting = CustomerDirector.Instance != null ? CustomerDirector.Instance.KnownRequest : null;
            yield return (story.id, story.name, ShopProgress.StoryStep(story.id) > 0 || waiting != null && waiting.Name == story.name);
        }
    }

    private void OpenEntry(string id)
    {
        selectedEntry = id;
        Transform old = journalArea.Find("Entry");
        if (old != null)
        {
            old.name = "Old entry";
            old.gameObject.SetActive(false);
            Destroy(old.gameObject);
        }
        video.Stop();

        RectTransform entry = PotiondexController.NewRect("Entry", journalArea);
        Place(entry, new Rect(476, -34, 1280, 740));
        if (id == null)
        {
            Label(entry, tab == Tab.People ? "Read Alderwick's will at the counter. Everyone who visits after that is written down here."
                : tab == Tab.Stations ? "Touch any station with a yellow mark and it is written down here."
                : "Brew a Health potion, then wake the portal arch with the staff.", new Rect(8, 0, 1200, 120), 28);
            return;
        }

        switch (tab)
        {
            case Tab.People:
                ScrollText(entry, id == "alderwick" ? WillEntry() : PersonEntry(CustomerStories.Load().customers.First(story => story.id == id)), new Rect(0, 0, 1280, 740));
                break;
            case Tab.Stations:
                StationInfo station = StationGuide.Find(id);
                Picture(entry, station, new Rect(0, 0, 640, 400));
                ScrollText(entry, StationText(station), new Rect(672, 0, 608, 740));
                break;
            case Tab.Places:
                ScrollText(entry, PlaceEntry(WorldCatalog.Find(id)), new Rect(0, 0, 1280, 740));
                break;
        }
    }

    private string WillEntry()
    {
        string text = $"<size=135%><color=#C79CFF>Uncle Alderwick</color></size>\n{Quiet}<i>He left you the shop.</i></color>\n\n{(will != null ? will.Message : string.Empty)}";
        if (UncleEnding.HasReadNotes) text += $"\n\n{Gold}From the hidden study</color>\n\n{UncleEnding.NotesText()}";
        if (UncleEnding.ChosenDestiny is UncleEnding.Destiny destiny) text += $"\n\n{Gold}Liquid Fate: {destiny.Title}</color>\n{destiny.Epilogue}";
        return text;
    }

    private static string PersonEntry(CustomerStory story)
    {
        var text = new StringBuilder($"<size=135%><color=#C79CFF>{story.name}</color></size>\n{Quiet}<i>{story.bio}</i></color>\n\n");
        int finished = Mathf.Min(ShopProgress.StoryStep(story.id), story.visits.Length);
        for (int i = 0; i < finished; i++)
        {
            StoryVisit visit = story.visits[i];
            text.AppendLine($"{Gold}Visit {i + 1}: {visit.potion}</color>");
            text.AppendLine(visit.journal);
            text.AppendLine($"{Quiet}<i>\"{visit.request}\"</i>");
            text.AppendLine($"<i>\"{visit.thanks}\"</i>");
            string keepsake = UncleEnding.FindKeepsake(visit.keepsake)?.Name;
            text.AppendLine($"Left {visit.amount} {RareIngredients.DisplayName(visit.gift)}{(keepsake != null ? $" and {keepsake}" : string.Empty)}.</color>\n");
        }

        if (finished == story.visits.Length) text.Append($"{Gold}Their story is finished.</color>");
        else
        {
            CustomerRequest waiting = CustomerDirector.Instance != null ? CustomerDirector.Instance.KnownRequest : null;
            StoryVisit coming = story.visits[finished];
            string next = coming.potion;
            text.Append(waiting != null && waiting.Name == story.name
                ? $"{Gold}At the counter now, waiting for {waiting.Potion}.</color>"
                : CustomerDirector.IsDue(coming) ? $"{Quiet}They will be back soon.</color>"
                : coming.afterAll && CustomerDirector.CanBrew(next) ? $"{Quiet}They will be back once every formula in the Potiondex has been brewed.</color>"
                : $"{Quiet}They will be back when you can brew {next}.</color>");
        }
        return text.ToString();
    }

    private static string StationText(StationInfo station)
    {
        var text = new StringBuilder($"<size=135%><color=#C79CFF>{station.Name}</color></size>\n{station.Purpose}\n\n");
        for (int i = 0; i < station.Steps.Length; i++) text.AppendLine($"{Gold}{i + 1}.</color> {station.Steps[i]}\n");
        return text.ToString();
    }

    private static string PlaceEntry(WorldInfo world)
    {
        var text = new StringBuilder($"<size=135%><color=#C79CFF>{world.Name}</color></size>\n{world.Hint}\n\n{Gold}Grows here</color>\n");
        foreach (string species in world.Species)
            text.AppendLine(WorldCatalog.IsWanted(species)
                ? $"{RareIngredients.DisplayName(species)}  {Quiet}{ShopProgress.RareStock(species)} on the rack</color>"
                : $"{Quiet}Something you have no formula for yet</color>");
        return text.ToString();
    }

    // Story windows: notes, the uncle's cauldron and Liquid Fate

    /// <summary>
    /// A window with a heading, some text and a row of buttons. Each button is named after its caption, so the
    /// playtest can press it. closed runs once when the window goes away, whichever way it is closed.
    /// </summary>
    internal static void ShowStory(string heading, string body, Action closed, params (string Caption, Action Pressed)[] buttons)
    {
        if (instance == null || !instance.enabled) return;
        instance.storyClosed = null;
        instance.BuildStory(heading, body, buttons);
        instance.Show(Page.Story);
        instance.storyClosed = closed;
    }

    internal static bool PressStory(string caption)
    {
        if (instance == null || instance.page != Page.Story) return false;
        Button button = instance.storyBody.GetComponentsInChildren<Button>().FirstOrDefault(candidate => candidate.name == caption && candidate.interactable);
        if (button == null) return false;
        button.onClick.Invoke();
        return true;
    }

    internal static string StoryHeading => instance != null && instance.page == Page.Story && instance.storyBody != null
        ? instance.storyBody.GetComponentInChildren<TMP_Text>().text : null;

    internal static bool CreditsRolling => instance != null && instance.page == Page.Credits;

    private void BuildStory(string heading, string body, (string Caption, Action Pressed)[] buttons)
    {
        storyLocked = false;
        if (storyBody != null) Destroy(storyBody.gameObject);
        storyBody = PotiondexController.NewRect("Body", story);
        PotiondexController.Stretch(storyBody, 0f);
        TMP_Text title = Label(storyBody, heading, new Rect(44, -36, 992, 50), 32);
        title.color = Heading;
        title.alignment = TextAlignmentOptions.Center;
        ScrollText(storyBody, body, new Rect(64, -104, 952, 460));

        float width = Mathf.Min(300f, (992f - 20f * (buttons.Length - 1)) / Mathf.Max(1, buttons.Length));
        float left = 44f + (992f - (width * buttons.Length + 20f * (buttons.Length - 1))) * .5f;
        for (int i = 0; i < buttons.Length; i++)
        {
            Action pressed = buttons[i].Pressed;
            Button button = AddButton(storyBody, buttons[i].Caption, new Rect(left + i * (width + 20f), -592, width, 54), () => pressed(), 22);
            button.name = buttons[i].Caption;
        }
    }

    /// <summary>Drinking Liquid Fate: three threads, one destiny.</summary>
    internal static void OpenDestinies()
    {
        string body = "Three threads hang in the air in front of you, gold and humming. Each one has somewhere it wants to go. " +
            "You can only follow one, but the cauldron in the study will brew another bottle if you change your mind.\n\n" +
            string.Join("\n\n", UncleEnding.Destinies.Select(destiny => $"{Gold}{destiny.Title}</color>\n{destiny.Choice}"));
        ShowStory("LIQUID FATE", body, null, UncleEnding.Destinies
            .Select(destiny => (destiny.Title, (Action)(() => instance.Choose(destiny)))).ToArray());
        if (instance != null) instance.storyLocked = true;
    }

    private void Choose(UncleEnding.Destiny destiny)
    {
        UncleEnding.Choose(destiny.Id);
        bool first = !UncleEnding.HasSeenCredits;
        ShowStory(destiny.Title.ToUpperInvariant(), destiny.Epilogue, null,
            (first ? "Roll the credits" : "Back to the shop", first ? RollCredits : () => Show(Page.Closed)));
    }

    internal static void RollCredits()
    {
        if (instance == null) return;
        instance.Show(Page.Credits);
        instance.StartCoroutine(instance.Roll());
    }

    private IEnumerator Roll()
    {
        if (creditsRoll != null) Destroy(creditsRoll.gameObject);
        creditsRoll = PotiondexController.NewRect("Roll", credits);
        creditsRoll.anchorMin = creditsRoll.anchorMax = creditsRoll.pivot = new Vector2(.5f, 1f);
        TMP_Text text = Label(creditsRoll, CreditsText(), new Rect(0, 0, 1400, 100), 30);
        text.alignment = TextAlignmentOptions.Top;
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = new Vector2(.5f, 1f);
        text.rectTransform.anchoredPosition = Vector2.zero;
        text.ForceMeshUpdate();
        float height = text.preferredHeight;
        text.rectTransform.sizeDelta = new Vector2(1400, height);

        float screen = credits.rect.height, y = -screen;
        PlaytestLog.Event("Ending", "Credits");
        // About fifty seconds for the whole roll. Any key but Escape speeds it up.
        while (y < height)
        {
            Keyboard keyboard = Keyboard.current;
            float speed = keyboard != null && keyboard.anyKey.isPressed ? 600f : 110f;
            y += Time.unscaledDeltaTime * speed * Mathf.Max(1f, height / 5500f);
            creditsRoll.anchoredPosition = new Vector2(0f, y);
            yield return null;
        }
        UncleEnding.MarkCreditsSeen();
        Show(Page.Closed);
        ShopHud.Toast("The shop is still yours. The bell over the door rings.");
    }

    private static string CreditsText()
    {
        var text = new StringBuilder();
        text.AppendLine($"<size=180%>{Gold}Potion Shop</color></size>\n\n");
        UncleEnding.Destiny destiny = UncleEnding.ChosenDestiny;
        if (destiny != null) text.AppendLine($"{Quiet}<i>{destiny.Epilogue}</i></color>\n\n\n");
        foreach (CustomerStory person in CustomerStories.Load().customers)
        {
            text.AppendLine($"<color=#C79CFF>{person.name}</color>\n{Quiet}{person.visits[person.visits.Length - 2].journal}</color>\n\n");
        }
        text.AppendLine($"<color=#C79CFF>Old Maud, Captain Pike and the Widow Crane</color>\n{Quiet}Still owed a game on Thursday.</color>\n\n");
        text.AppendLine($"<color=#C79CFF>Uncle Alderwick</color>\n{Quiet}One ingredient away, for thirty years. It was people.</color>\n\n\n");
        var thirdParty = Resources.Load<TextAsset>("Credits/THIRD_PARTY_CREDITS");
        if (thirdParty != null) text.AppendLine($"<size=70%>{thirdParty.text}</size>\n\n\n");
        text.AppendLine($"<size=140%>{Gold}Thank you for playing.</color></size>");
        return text.ToString();
    }

    // Bones

    internal static void OpenBones(GhostTable table)
    {
        if (instance == null || !instance.enabled) return;
        instance.ghostTable = table;
        instance.NewRound(table.RulesLine);
        instance.Show(Page.Bones);
    }

    /// <summary>The playtest presses the same buttons a person would.</summary>
    internal static bool PressBones(string caption)
    {
        if (instance == null || instance.page != Page.Bones) return false;
        Button button = instance.bonesBody.GetComponentsInChildren<Button>().FirstOrDefault(candidate => candidate.name == caption && candidate.interactable);
        if (button == null) return false;
        button.onClick.Invoke();
        return true;
    }

    internal static BonesGame CurrentRound => instance != null && instance.page == Page.Bones ? instance.round : null;
    internal static bool GhostsThrowing => instance != null && instance.ghostsThrowing;

    private void NewRound(string note)
    {
        round = ghostTable.NewRound();
        roundNote = note;
        DrawBones();
        if (round.Current == null || !round.Current.IsPerson) StartCoroutine(GhostTurns());
    }

    private void DrawBones()
    {
        if (bonesBody != null) Destroy(bonesBody.gameObject);
        bonesBody = PotiondexController.NewRect("Body", bones);
        PotiondexController.Stretch(bonesBody, 0f);
        TMP_Text title = Label(bonesBody, "BONES AT THE ROUND TABLE", new Rect(44, -36, 992, 50), 32);
        title.color = Heading;

        for (int i = 0; i < round.Players.Count; i++)
        {
            BonesGame.Player hand = round.Players[i];
            float y = -104 - i * 86;
            Color colour = hand.IsPerson ? Ink : Color.Lerp(ghostTable.Ghosts[i].Colour, Color.white, .35f);
            bool turn = round.Current == hand;
            TMP_Text name = Label(bonesBody, (turn ? "> " : string.Empty) + hand.Name, new Rect(44, y - 14, 300, 44), 26);
            name.color = colour;
            for (int b = 0; b < hand.Bones.Count; b++)
            {
                Image bone = PotiondexController.NewImage("Bone", bonesBody);
                bone.sprite = codex.MenuShape;
                bone.type = Image.Type.Sliced;
                bone.color = new Color(.93f, .89f, .8f);
                Place(bone.rectTransform, new Rect(350 + b * 70, y, 60, 60));
                TMP_Text pips = Label(bone.rectTransform, hand.Bones[b].ToString(), new Rect(0, 0, 60, 60), 32);
                pips.color = new Color(.2f, .14f, .26f);
                pips.alignment = TextAlignmentOptions.Center;
            }
            string state = hand.Broke ? $"{Quiet}broke</color>" : hand.Total == BonesGame.Target ? $"{Gold}thirteen!</color>"
                : hand.Standing ? $"{Quiet}stands</color>" : string.Empty;
            Label(bonesBody, $"{hand.Total}  {state}", new Rect(860, y - 14, 200, 44), 28);
        }

        TMP_Text note = Label(bonesBody, roundNote, new Rect(44, -452, 992, 150), 24);
        note.enableAutoSizing = true;
        note.fontSizeMin = 16;
        note.fontSizeMax = 24;

        bool yours = round.Current != null && round.Current.IsPerson && !ghostsThrowing;
        if (yours)
        {
            AddButton(bonesBody, "Throw a bone", new Rect(220, -620, 300, 54), ThrowBone, 24).name = "Throw";
            AddButton(bonesBody, "Stand", new Rect(560, -620, 300, 54), StandHand, 24).name = "Stand";
        }
        else if (round.Over)
        {
            AddButton(bonesBody, "Another round", new Rect(220, -620, 300, 54), () => NewRound(string.Empty), 24).name = "Again";
            AddButton(bonesBody, "Leave the table", new Rect(560, -620, 300, 54), () => Show(Page.Closed), 24).name = "Leave";
        }
    }

    private void ThrowBone()
    {
        int bone = round.Throw();
        roundNote = round.Person.Broke ? $"A {bone}. Your hand breaks." : round.Person.Total == BonesGame.Target ? $"A {bone}. Thirteen!" : $"A {bone}.";
        AfterYou();
    }

    private void StandHand()
    {
        round.Stand();
        roundNote = $"You stand on {round.Person.Total}.";
        AfterYou();
    }

    private void AfterYou()
    {
        DrawBones();
        if (!round.Over && !round.Current.IsPerson) StartCoroutine(GhostTurns());
        else if (round.Over) Finish();
    }

    private IEnumerator GhostTurns()
    {
        ghostsThrowing = true;
        DrawBones();
        while (!round.Over && !round.Current.IsPerson)
        {
            yield return new WaitForSecondsRealtime(.8f);
            int index = round.Turn;
            GhostTable.Ghost ghost = ghostTable.Ghosts[index];
            if (round.GhostWantsToThrow())
            {
                round.Throw();
                BonesGame.Player hand = round.Players[index];
                roundNote = $"{ghost.Name}: \"{ghostTable.LineFor(index, hand.Broke ? ghost.Breaks : ghost.Throws)}\"";
            }
            else
            {
                round.Stand();
                roundNote = $"{ghost.Name}: \"{ghostTable.LineFor(index, ghost.Stands)}\"";
            }
            DrawBones();
        }
        ghostsThrowing = false;
        if (round.Over) Finish();
        else DrawBones();
    }

    private void Finish()
    {
        roundNote = ghostTable.Settle(round);
        DrawBones();
    }

    // Lesson

    private void BuildLesson(StationInfo station)
    {
        if (lessonBody != null) Destroy(lessonBody.gameObject);
        lessonBody = PotiondexController.NewRect("Body", lesson);
        PotiondexController.Stretch(lessonBody, 0f);
        Picture(lessonBody, station, new Rect(44, -48, 480, 300));
        TMP_Text note = Label(lessonBody, "Added to your journal (J)", new Rect(44, -364, 480, 40), 20);
        note.color = Heading;
        note.alignment = TextAlignmentOptions.Center;
        TMP_Text text = Label(lessonBody, StationText(station), new Rect(556, -44, 480, 500), 24);
        text.enableAutoSizing = true;
        text.fontSizeMin = 16;
        text.fontSizeMax = 24;
        AddButton(lessonBody, "Got it", new Rect(440, -560, 200, 50), () => Show(Page.Closed), 24);
    }

    /// <summary>The station's recorded clip, or its picture when there is no clip.</summary>
    private void Picture(RectTransform parent, StationInfo station, Rect rect)
    {
        RectTransform slot = PotiondexController.NewRect("Picture", parent);
        Place(slot, rect);
        var image = slot.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        var picture = Resources.Load<Texture2D>($"Stations/{station.Id}");
        image.texture = picture;
        image.color = picture != null ? Color.white : NodeLocked;

        var clip = Resources.Load<VideoClip>($"Stations/{station.Id}");
        if (clip == null) return;
        video.clip = clip;
        video.prepareCompleted -= StartPrepared;
        video.prepareCompleted += StartPrepared;
        video.Prepare();

        void StartPrepared(VideoPlayer source)
        {
            source.prepareCompleted -= StartPrepared;
            if (image == null || source.clip != clip) return;
            source.Play();
            image.texture = videoFrame;
            image.color = Color.white;
        }
    }

    // Parts

    private void Title(RectTransform parent, string value)
    {
        TMP_Text title = Label(parent, value, new Rect(70, -48, 480, 56), 40);
        title.color = Heading;
    }

    private void ScrollText(RectTransform parent, string value, Rect rect)
    {
        Image view = PotiondexController.NewImage("Scroll", parent);
        view.color = Color.clear;
        Place(view.rectTransform, rect);
        view.gameObject.AddComponent<RectMask2D>();
        TMP_Text text = Label(view.rectTransform, value, new Rect(8, 0, rect.width - 24, rect.height), 26);
        text.paragraphSpacing = 8;
        text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = text.rectTransform;
        scroll.viewport = view.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
    }

    private Button AddButton(RectTransform parent, string caption, Rect rect, UnityAction action, float size)
    {
        Image slot = PotiondexController.NewImage(caption, parent);
        slot.color = new Color(.31f, .21f, .44f);
        slot.sprite = codex.MenuShape;
        slot.type = Image.Type.Sliced;
        Place(slot.rectTransform, rect);
        Button button = slot.gameObject.AddComponent<Button>();
        ColorBlock colours = button.colors;
        colours.highlightedColor = colours.selectedColor = new Color(1f, .86f, 1f);
        colours.disabledColor = new Color(.6f, .52f, .75f);
        button.colors = colours;
        button.onClick.AddListener(action);
        TMP_Text label = Label(slot.rectTransform, caption, new Rect(0, 0, rect.width, rect.height), size);
        label.alignment = TextAlignmentOptions.Center;
        return button;
    }

    private TMP_Text Label(RectTransform parent, string value, Rect rect, float size)
    {
        TextMeshProUGUI label = codex.NewText(value, parent, size, Ink);
        Place(label.rectTransform, rect);
        label.raycastTarget = false;
        return label;
    }

    private static void Place(RectTransform target, Rect rect)
    {
        target.anchorMin = target.anchorMax = target.pivot = Vector2.up;
        target.anchoredPosition = rect.position;
        target.sizeDelta = rect.size;
    }

    /// <summary>Enchantments as Potiondex squares: the same size, spacing, borders, lines, tooltips, panning and zoom.</summary>
    private sealed class EnchantmentTree : MonoBehaviour
    {
        private const float NodeSize = 112f, IconSize = 84f, Half = NodeSize * .5f;

        private readonly List<Square> squares = new List<Square>();
        private readonly List<(Image Part, Enchantment Target)> lines = new List<(Image, Enchantment)>();
        private PotiondexController codex;
        private CodexPanSurface surface;
        private CodexTooltip tooltip;
        private RectTransform map;

        internal void Build(PotiondexController owner, RectTransform area, CodexTooltip note)
        {
            codex = owner;
            tooltip = note;
            PotiondexSettings settings = owner.Settings;
            map = PotiondexController.NewRect("Enchantment tree", area);
            map.anchorMin = map.anchorMax = new Vector2(.5f, .5f);
            map.pivot = new Vector2(.5f, 1f);
            surface = area.gameObject.AddComponent<CodexPanSurface>();
            surface.Initialize(map, settings);

            float y = -140f;
            foreach (IGrouping<string, Enchantment> section in EnchantmentCatalog.All.GroupBy(item => item.Section))
            {
                TextMeshProUGUI label = owner.NewText(section.Key.ToUpperInvariant(), map, 24, Heading);
                label.raycastTarget = false;
                Anchor(label.rectTransform, new Vector2(-760f, y) + settings.sectionTitleOffset, new Vector2(420, 36));
                foreach (Enchantment item in section)
                {
                    var position = new Vector2((item.Column - .5f) * settings.horizontalBoxGap, y - item.Row * settings.verticalBoxGap);
                    squares.Add(new Square(this, item, position));
                }
                y -= (section.Max(item => item.Row) + 1.35f) * settings.verticalBoxGap;
            }
            map.sizeDelta = new Vector2(1900f, -y + 60f);
            foreach (Square square in squares.Where(square => square.Item.After != null))
                Connect(squares.First(other => other.Item.Key == square.Item.After), square);
        }

        internal void Refresh(bool resetView)
        {
            if (resetView)
            {
                tooltip.Hide();
                surface.ResetView();
            }
            foreach (Square square in squares) square.Refresh();
            foreach ((Image part, Enchantment target) in lines)
                part.color = target.IsApplied ? codex.Settings.unlockGold : new Color(.25f, .42f, .55f, .75f);
        }

        private void Update()
        {
            // Squares that can be applied breathe so they stand out from locked ones.
            float glow = .5f + .5f * Mathf.Sin(Time.unscaledTime * 3f);
            foreach (Square square in squares)
                if (square.Item.CanApply) square.Backing.color = Color.Lerp(NodeOpen, new Color(.45f, .32f, .62f), glow);
        }

        private void Apply(Enchantment item)
        {
            if (!item.CanApply) return;
            ShopProgress.Record(item.Key);
            PlaytestLog.Event("Enchantment", item.Name);
            if (codex.Settings.unlockSfx != null) AudioSource.PlayClipAtPoint(codex.Settings.unlockSfx, Vector3.zero, .65f);
            instance.RefreshEnchantments(false);
        }

        private void Connect(Square from, Square to)
        {
            Vector2 start = from.Position + new Vector2(Half, 0f), end = to.Position - new Vector2(Half, 0f);
            float middle = (start.x + end.x) * .5f;
            if (Mathf.Approximately(start.y, end.y)) Line(start, end, to.Item);
            else
            {
                Line(start, new Vector2(middle, start.y), to.Item);
                Line(new Vector2(middle, start.y), new Vector2(middle, end.y), to.Item);
                Line(new Vector2(middle, end.y), end, to.Item);
            }
            Image arrow = PotiondexController.NewImage("Arrow", map);
            arrow.sprite = codex.ArrowSprite;
            Anchor(arrow.rectTransform, end, new Vector2(14f, 14f));
            arrow.rectTransform.SetAsFirstSibling();
            lines.Add((arrow, to.Item));
        }

        private void Line(Vector2 start, Vector2 end, Enchantment target)
        {
            Image line = PotiondexController.NewImage("Flow branch", map);
            Vector2 size = new Vector2(Mathf.Max(3f, Mathf.Abs(end.x - start.x)), Mathf.Max(3f, Mathf.Abs(end.y - start.y)));
            Anchor(line.rectTransform, (start + end) * .5f, size);
            line.rectTransform.SetAsFirstSibling();
            lines.Add((line, target));
        }

        private static void Anchor(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static string Describe(Enchantment item) =>
            $"<b>{item.Name}</b>\n<size=75%>{StationGuide.Find(item.Station).Name}</size>\n\n{item.Description}\n\n" +
            (item.IsApplied ? $"{Gold}Applied</color>" : item.CanApply ? $"{Gold}Click to apply</color>" : $"{Quiet}{item.Requirement}</color>");

        private sealed class Square
        {
            internal readonly Enchantment Item;
            internal readonly Vector2 Position;
            internal readonly Image Backing;
            private readonly RawImage icon;
            private readonly Image padlock;
            private readonly GameObject border;
            private readonly Texture2D picture;

            internal Square(EnchantmentTree tree, Enchantment item, Vector2 position)
            {
                Item = item;
                Position = position;
                Backing = PotiondexController.NewImage(item.Name, tree.map);
                Backing.sprite = tree.codex.MenuShape;
                Backing.type = Image.Type.Sliced;
                Anchor(Backing.rectTransform, position, Vector2.one * NodeSize);

                picture = Resources.Load<Texture2D>($"Stations/{item.Station}");
                RectTransform slot = PotiondexController.NewRect("Icon", Backing.transform);
                slot.sizeDelta = Vector2.one * IconSize;
                icon = slot.gameObject.AddComponent<RawImage>();
                icon.texture = picture;
                icon.raycastTarget = false;
                // Station pictures are wide. Show their square middle.
                if (picture != null)
                {
                    float share = (float)picture.height / picture.width;
                    icon.uvRect = new Rect((1f - share) * .5f, 0f, share, 1f);
                }
                padlock = PotiondexController.NewImage("Locked", Backing.transform);
                padlock.rectTransform.sizeDelta = Vector2.one * IconSize;
                padlock.sprite = tree.codex.LockedIcon;
                padlock.color = new Color(.56f, .5f, .65f);
                padlock.raycastTarget = false;
                border = tree.codex.CreateGoldBorder(Backing.transform);

                var events = Backing.gameObject.AddComponent<EventTrigger>();
                Listen(events, EventTriggerType.PointerEnter, data => tree.tooltip.Show(Describe(item), data.position));
                Listen(events, EventTriggerType.PointerExit, _ => tree.tooltip.Hide());
                Listen(events, EventTriggerType.PointerClick, data =>
                {
                    if (data.dragging) return;
                    tree.Apply(item);
                    tree.tooltip.Show(Describe(item), data.position);
                });
                // An EventTrigger swallows drags and scrolling, so hand them to the map.
                Listen(events, EventTriggerType.Drag, tree.surface.OnDrag);
                Listen(events, EventTriggerType.Scroll, tree.surface.OnScroll);
            }

            internal void Refresh()
            {
                bool open = Item.IsApplied || Item.CanApply;
                Backing.color = open ? NodeOpen : NodeLocked;
                icon.enabled = open && picture != null;
                padlock.enabled = !open;
                border.SetActive(Item.IsApplied);
            }

            private static void Listen(EventTrigger events, EventTriggerType type, Action<PointerEventData> action)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(data => action((PointerEventData)data));
                events.triggers.Add(entry);
            }
        }
    }
}
