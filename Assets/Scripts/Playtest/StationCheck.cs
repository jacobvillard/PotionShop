#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Stands at every station circle, aims at it and presses the real keys, then opens the journal and the enchantments.
/// It finds what the automated playthrough cannot: circles that are hidden, out of reach or do not answer.
/// Pictures go to PlaytestLogs/Screens. Editor only.
/// </summary>
internal sealed class StationCheck : MonoBehaviour
{
    internal static bool IsDone { get; set; }

    private PlayerInteraction hands;
    private Camera view;
    private string folder;

    /// <summary>Plays only the ending: a shop with every formula brewed, the cupboard, the study and Liquid Fate.</summary>
    private static bool endingOnly;

    internal static void Begin(bool ending = false)
    {
        endingOnly = ending;
        new GameObject(ending ? "Ending check" : "Station check").AddComponent<StationCheck>();
    }

    private IEnumerator Start()
    {
        Application.runInBackground = true;
        // Keys have to count even when the Editor is not the window in front.
        InputSettings settings = InputSystem.settings;
        (InputSettings.BackgroundBehavior background, InputSettings.EditorInputBehaviorInPlayMode editor) = (settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        // A keyboard switched off when the Editor lost focus stays off until it is switched back on.
        if (!Keyboard.current.enabled) InputSystem.EnableDevice(Keyboard.current);
        folder = Path.Combine(PlaytestLog.Folder, "Screens");
        Directory.CreateDirectory(folder);
        ShopProgress.Record(ShopProgress.Will);
        hands = PlayerEffects.Instance.Interaction;
        view = hands.PlayerCamera;
        CustomerDirector.Instance.enabled = false;
        yield return new WaitForSecondsRealtime(1.5f);

        if (endingOnly) yield return Ending();
        else
        {
            foreach (StationInfo station in StationGuide.All) yield return Check(station);
            yield return Menus();
            yield return Ghosts();
        }
        PlayerController.Instance.enabled = true;
        settings.backgroundBehavior = background;
        settings.editorInputBehaviorInPlayMode = editor;
        IsDone = true;
    }

    private IEnumerator Check(StationInfo station)
    {
        StationMarker marker = FindObjectsByType<StationMarker>().FirstOrDefault(found => found.StationId == station.Id);
        if (marker == null) { PlaytestLog.Event("Problem", $"{station.Name} has no circle"); yield break; }
        Vector3 target = marker.transform.position;
        if (!FindSpot(target, out Vector3 spot)) { PlaytestLog.Event("Problem", $"The circle for {station.Name} at {target} cannot be seen from anywhere near it"); yield break; }

        // The player's own look script would turn the camera back.
        PlayerController.Instance.enabled = false;
        PlayerEffects.Instance.MoveTo(spot);
        yield return null;
        view.transform.rotation = Quaternion.LookRotation(marker.transform.position - view.transform.position);
        yield return new WaitForSecondsRealtime(.3f);
        yield return Picture($"station-{station.Id}-1-new");
        yield return Press(Key.E);
        bool opened = ShopMenus.IsOpen;
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Picture($"station-{station.Id}-2-lesson");
        if (!opened) { PlaytestLog.Event("Problem", $"Pressing E on the circle for {station.Name} opened nothing"); yield break; }
        yield return Press(Key.E);
        if (ShopMenus.IsOpen) { PlaytestLog.Event("Problem", $"Pressing E did not close the window for {station.Name}"); ShopMenus.Close(); }
        yield return new WaitForSecondsRealtime(.3f);
        if (!StationGuide.IsLearned(station.Id)) PlaytestLog.Event("Problem", $"{station.Name} was not added to the journal");
        else PlaytestLog.Event("Note", $"{station.Name}: circle, window and journal work");
    }

    private IEnumerator Menus()
    {
        foreach (string recipe in new[] { "Health", "Regeneration", "Speed", "Antidote" }) PotiondexProgress.MarkBrewed(recipe);
        for (int i = 0; i < 5; i++) ShopProgress.AddRenown();
        for (int i = 0; i < 2; i++) ShopProgress.AdvanceStory("aldrice");
        foreach (Key key in new[] { Key.J, Key.L, Key.K })
        {
            yield return Press(key);
            yield return new WaitForSecondsRealtime(1f);
            if (key == Key.J)
            {
                if (!ShopMenus.IsOpen) PlaytestLog.Event("Problem", "J did not open the journal");
                for (int tab = 0; tab < 3; tab++)
                {
                    ShopMenus.OpenJournal(tab);
                    yield return new WaitForSecondsRealtime(1.2f);
                    yield return Picture($"menu-journal-{tab}");
                }
            }
            else
            {
                if (key == Key.L && !ShopMenus.IsOpen) PlaytestLog.Event("Problem", "L did not open the enchantments");
                yield return Picture(key == Key.L ? "menu-enchantments" : "menu-potiondex");
            }
            yield return Press(Key.Escape);
            yield return new WaitForSecondsRealtime(.5f);
        }
    }

    /// <summary>Drinks Spirit Sight, sits at the ghosts' table with the real E key and plays Bones until two wins.</summary>
    private IEnumerator Ghosts()
    {
        GhostTable table = GhostTable.Instance;
        if (table == null) { PlaytestLog.Event("Problem", "There is no ghost table"); yield break; }
        Vector3 seat = table.SeatPosition + Vector3.up * .7f;
        if (!FindSpot(seat, out Vector3 spot)) { PlaytestLog.Event("Problem", "The ghosts' empty chair cannot be seen from anywhere near it"); yield break; }
        PlayerController.Instance.enabled = false;
        PlayerEffects.Instance.MoveTo(spot);
        yield return null;
        view.transform.rotation = Quaternion.LookRotation(table.transform.position + Vector3.up * .9f - view.transform.position);
        yield return new WaitForSecondsRealtime(.5f);
        yield return Picture("ghosts-1-before");
        if (GhostTable.IsSeen) PlaytestLog.Event("Problem", "The ghosts show without Spirit Sight");

        PlayerEffects.Instance.TryDrink(PotionCatalog.Find("Spirit Sight"));
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Picture("ghosts-2-seen");
        if (!GhostTable.IsSeen) { PlaytestLog.Event("Problem", "Spirit Sight did not show the ghosts"); yield break; }
        yield return new WaitForSecondsRealtime(5f);
        yield return Picture("ghosts-3-talking");

        view.transform.rotation = Quaternion.LookRotation(seat - view.transform.position);
        yield return new WaitForSecondsRealtime(.3f);
        yield return Press(Key.E);
        yield return new WaitForSecondsRealtime(.5f);
        if (ShopMenus.CurrentRound == null) { PlaytestLog.Event("Problem", "Pressing E on the empty chair did not start Bones"); yield break; }
        yield return Picture("ghosts-4-table");

        int start = GhostTable.Wins, rounds = 0;
        while (GhostTable.Wins - start < 2 && rounds < 25)
        {
            BonesGame round = ShopMenus.CurrentRound;
            float until = Time.realtimeSinceStartup + 30f;
            while (!round.Over && Time.realtimeSinceStartup < until)
            {
                if (!ShopMenus.GhostsThrowing && round.Current != null && round.Current.IsPerson)
                {
                    // As a person would: the ghosts' hands are on show, so throw until level with the best of them.
                    int beat = round.Players.Where(hand => !hand.IsPerson && !hand.Broke).Select(hand => hand.Total).DefaultIfEmpty(0).Max();
                    ShopMenus.PressBones(round.Current.Total < beat ? "Throw" : "Stand");
                }
                yield return new WaitForSecondsRealtime(.3f);
            }
            yield return new WaitForSecondsRealtime(.5f);
            rounds++;
            BonesGame.Player winner = round.Winner;
            PlaytestLog.Event("Note", $"Bones round {rounds}: " + string.Join(", ", round.Players.Select(hand => $"{hand.Name} {hand.Total}")) + $", winner {(winner == null ? "nobody" : winner.Name)}");
            if (rounds == 1) yield return Picture("ghosts-5-first-round");
            if (winner != null && winner.IsPerson && GhostTable.Wins - start == 1) yield return Picture("ghosts-6-first-win");
            if (GhostTable.Wins - start < 2 && !ShopMenus.PressBones("Again")) { PlaytestLog.Event("Problem", "Another round could not be started"); break; }
        }
        if (GhostTable.Wins - start < 2) PlaytestLog.Event("Problem", $"Won only {GhostTable.Wins - start} rounds of Bones in {rounds}");
        else PlaytestLog.Event("Note", $"Won two rounds of Bones in {rounds}");
        ShopMenus.PressBones("Leave");
        yield return new WaitForSecondsRealtime(.5f);
        if (ShopMenus.IsOpen) PlaytestLog.Event("Problem", "Leave the table did not close Bones");
    }

    /// <summary>
    /// Starts from a shop where every formula is brewed and every story is at its last visit, then plays the ending
    /// with the real E key: the cupboard, the three last visits, the study, the notes, the cauldron and Liquid Fate.
    /// </summary>
    private IEnumerator Ending()
    {
        HiddenStudy hidden = HiddenStudy.Instance;
        if (hidden == null) { PlaytestLog.Event("Problem", "There is no hidden study in the scene"); yield break; }
        foreach (PotiondexGraph.Entry entry in PotiondexGraph.All) PotiondexProgress.MarkBrewed(entry.Recipe);
        foreach (CustomerStory story in CustomerStories.Load().customers)
            while (ShopProgress.StoryStep(story.id) < story.visits.Length - 1) ShopProgress.AdvanceStory(story.id);
        foreach ((string species, int amount) in UncleEnding.Ingredients) ShopProgress.ChangeRareStock(species, amount + 1);
        yield return new WaitForSecondsRealtime(1f);
        if (!UncleEnding.IsRevealed) PlaytestLog.Event("Problem", "Brewing everything did not reveal the study");
        if (UncleEnding.HasOpenedStudy) PlaytestLog.Event("Problem", "The cupboard swung before anyone could see it");

        // From across the alchemy room, watching the cupboard.
        PlayerController.Instance.enabled = false;
        Vector3 cupboard = hidden.DoorPosition;
        PlayerEffects.Instance.MoveTo(new Vector3(-5.2f, 1.1f, 4.6f));
        yield return null;
        view.transform.rotation = Quaternion.LookRotation(cupboard - view.transform.position);
        yield return new WaitForSecondsRealtime(.3f);
        yield return Picture("ending-1-cupboard");
        float until = Time.realtimeSinceStartup + 10f;
        while (!hidden.IsSwinging && !UncleEnding.HasOpenedStudy && Time.realtimeSinceStartup < until) yield return null;
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Picture("ending-2-swinging");
        until = Time.realtimeSinceStartup + 10f;
        while (!UncleEnding.HasOpenedStudy && Time.realtimeSinceStartup < until) yield return null;
        if (!UncleEnding.HasOpenedStudy) { PlaytestLog.Event("Problem", "The honey cupboard never swung open"); yield break; }
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Picture("ending-3-door");

        // The three last visits, as the shop would serve them.
        for (int i = 0; i < 3; i++)
        {
            CustomerRequest request = CustomerDirector.NextStory();
            if (request == null || string.IsNullOrEmpty(request.Keepsake)) { PlaytestLog.Event("Problem", $"Last visit {i + 1} did not come with a keepsake"); yield break; }
            PlaytestLog.Event("Note", $"{request.Name} asks for {request.Potion} and brings {request.Keepsake}");
            CustomerDirector.Instance.Served(request);
        }
        if (!UncleEnding.HasAllKeepsakes) { PlaytestLog.Event("Problem", "The last visits did not bring all three keepsakes"); yield break; }

        // Through the door with E.
        yield return GoTo(hidden.Door);
        yield return Press(Key.E);
        until = Time.realtimeSinceStartup + 5f;
        while (!HiddenStudy.IsInside && Time.realtimeSinceStartup < until) yield return null;
        if (!HiddenStudy.IsInside) { PlaytestLog.Event("Problem", "Pressing E on the hidden door did not open the study"); yield break; }
        yield return new WaitForSecondsRealtime(1.5f);
        PlayerController.Instance.enabled = false;
        yield return Picture("ending-4-study");

        UncleStudy study = hidden.Study;
        StudyPart[] parts = study.GetComponentsInChildren<StudyPart>();
        foreach (StudyPart note in parts.Where(part => part.Part == StudyPart.Kind.Note).OrderBy(part => part.NoteIndex))
        {
            yield return GoTo(note.GetComponent<Renderer>().bounds.center, note.GetComponent<Collider>());
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(.4f);
            if (ShopMenus.StoryHeading == null) { PlaytestLog.Event("Problem", $"Note {note.NoteIndex + 1} did not open"); continue; }
            yield return Picture($"ending-5-note-{note.NoteIndex + 1}");
            ShopMenus.PressStory("Put it down");
            yield return new WaitForSecondsRealtime(.3f);
        }
        if (!UncleEnding.HasReadNotes) PlaytestLog.Event("Problem", "Reading the letter was not recorded");

        yield return GoTo(parts.First(part => part.Part == StudyPart.Kind.Cauldron).GetComponent<Collider>());
        yield return Press(Key.E);
        yield return new WaitForSecondsRealtime(.4f);
        yield return Picture("ending-6-cauldron");
        if (!ShopMenus.PressStory("Brew Liquid Fate")) { PlaytestLog.Event("Problem", "The cauldron would not brew Liquid Fate"); yield break; }
        yield return new WaitForSecondsRealtime(1.5f);
        PotionBottle bottle = FindObjectsByType<PotionBottle>().FirstOrDefault(found => found.RecipeName == UncleEnding.FateRecipe);
        if (bottle == null) { PlaytestLog.Event("Problem", "No bottle of Liquid Fate appeared"); yield break; }
        yield return Aim(bottle.transform.position);
        yield return Picture("ending-7-bottle");

        PlayerEffects.Instance.TryDrink(bottle.Look);
        Destroy(bottle.gameObject);
        yield return new WaitForSecondsRealtime(.6f);
        yield return Picture("ending-8-destinies");
        if (!ShopMenus.PressStory(UncleEnding.Destinies[0].Title)) { PlaytestLog.Event("Problem", "The destinies did not open"); yield break; }
        yield return new WaitForSecondsRealtime(.4f);
        yield return Picture("ending-9-epilogue");
        ShopMenus.PressStory("Roll the credits");
        yield return new WaitForSecondsRealtime(4f);
        yield return Picture("ending-10-credits");
        // Holding a key speeds the credits up, as it would for a person.
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Space));
        until = Time.realtimeSinceStartup + 120f;
        while (ShopMenus.CreditsRolling && Time.realtimeSinceStartup < until) yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        if (ShopMenus.CreditsRolling) { PlaytestLog.Event("Problem", "The credits never finished"); yield break; }
        if (UncleEnding.Fate != UncleEnding.Destinies[0].Id || !UncleEnding.HasSeenCredits) PlaytestLog.Event("Problem", "The destiny or the credits were not saved");
        yield return new WaitForSecondsRealtime(.5f);

        StudyPart exit = parts.First(part => part.Part == StudyPart.Kind.Exit);
        PlayerController.Instance.enabled = false;
        yield return GoTo(exit.GetComponent<Collider>());
        yield return Press(Key.E);
        until = Time.realtimeSinceStartup + 5f;
        while (HiddenStudy.IsInside && Time.realtimeSinceStartup < until) yield return null;
        if (HiddenStudy.IsInside) { PlaytestLog.Event("Problem", "The study door did not lead back to the shop"); yield break; }
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Picture("ending-11-back");
        PlaytestLog.Event("Note", "The ending played through: cupboard, last visits, study, notes, Liquid Fate, destiny, credits and home");
    }

    /// <summary>Walks within reach of a point with a clear view of it, then looks at it.</summary>
    private IEnumerator GoTo(Collider goal) => GoTo(goal.bounds.center, goal);

    private IEnumerator GoTo(Vector3 target, Collider goal = null)
    {
        PlayerController.Instance.enabled = false;
        if (!FindSpot(target, out Vector3 spot, goal)) { PlaytestLog.Event("Problem", $"Nowhere to stand with a view of {target}"); yield break; }
        PlayerEffects.Instance.MoveTo(spot);
        yield return Aim(target);
    }

    /// <summary>Turns the player's camera on a point, as a person would before pressing E.</summary>
    private IEnumerator Aim(Vector3 target)
    {
        PlayerController.Instance.enabled = false;
        yield return null;
        view.transform.rotation = Quaternion.LookRotation(target - view.transform.position);
        yield return new WaitForSecondsRealtime(.3f);
    }

    /// <summary>A free place to stand with a clear line to the circle.</summary>
    private bool FindSpot(Vector3 target, out Vector3 spot, Collider goal = null)
    {
        Transform player = PlayerController.Instance.transform;
        var body = player.GetComponent<CharacterController>();
        float half = body.height * player.localScale.y * .5f, radius = body.radius * player.localScale.x;
        Vector3 eye = view.transform.position - player.position;
        eye.x = eye.z = 0f;
        foreach (float reach in new[] { 1.5f, 1.2f, 1.8f, 2.1f, .9f })
            for (int i = 0; i < 24; i++)
            {
                spot = target + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * reach;
                spot.y = half + .06f;
                Vector3 bend = Vector3.up * (half - radius);
                if (!Physics.CheckCapsule(spot - bend, spot + bend, radius, ~0, QueryTriggerInteraction.Ignore) &&
                    (!Physics.Linecast(spot + eye, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) ||
                     goal != null && hit.collider.transform.IsChildOf(goal.transform))) return true;
            }
        spot = default;
        return false;
    }

    private static IEnumerator Press(Key key)
    {
        // A busy or background Editor can take several frames to read a queued key, so wait until it has.
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        float until = Time.realtimeSinceStartup + 1f;
        while (!Keyboard.current[key].isPressed && Time.realtimeSinceStartup < until) yield return null;
        if (!Keyboard.current[key].isPressed) PlaytestLog.Event("Note", $"The {key} key never reached the game (keyboard on: {Keyboard.current.enabled})");
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        until = Time.realtimeSinceStartup + 1f;
        while (Keyboard.current[key].isPressed && Time.realtimeSinceStartup < until) yield return null;
        yield return null;
    }

    private IEnumerator Picture(string name)
    {
        yield return new WaitForEndOfFrame();
        Texture2D picture = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
        Destroy(picture);
    }
}
#endif
