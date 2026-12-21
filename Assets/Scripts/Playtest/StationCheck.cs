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

    internal static void Begin() => new GameObject("Station check").AddComponent<StationCheck>();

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

        foreach (StationInfo station in StationGuide.All) yield return Check(station);

        yield return Menus();
        yield return Ghosts();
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

    /// <summary>A free place to stand with a clear line to the circle.</summary>
    private bool FindSpot(Vector3 target, out Vector3 spot)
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
                    !Physics.Linecast(spot + eye, target, ~0, QueryTriggerInteraction.Ignore)) return true;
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
