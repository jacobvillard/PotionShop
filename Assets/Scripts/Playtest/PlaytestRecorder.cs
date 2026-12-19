using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

/// <summary>Watches one session for PlaytestLog: where the player spends time, quiet stretches, frame rate and errors.</summary>
internal sealed class PlaytestRecorder : MonoBehaviour
{
    private const float QuietSeconds = 60f;
    private const float LabWallX = -1.2f;
    // Loading hitches at the start would otherwise always be the worst frame.
    private const float SettleSeconds = 5f;

    private readonly Dictionary<string, float> areaSeconds = new Dictionary<string, float>();
    private readonly List<string> quiet = new List<string>();
    private float played, lastEventTime, frameSeconds, worstFrame, worstAt;
    private int lastEventCount, frames, errors;
    private string lastError;

    private void Awake()
    {
        PlaytestLog.Begin();
        Application.logMessageReceived += OnUnityLog;
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= OnUnityLog;
        CloseQuietStretch();
        PlaytestLog.End(Summarise());
    }

    private void Update()
    {
        float real = Time.unscaledDeltaTime;
        // The scene clock is already back at zero when the summary is written.
        played = Time.timeSinceLevelLoad;
        if (Time.timeSinceLevelLoad > SettleSeconds)
        {
            frames++;
            frameSeconds += real;
            if (real > worstFrame)
            {
                worstFrame = real;
                worstAt = Time.timeSinceLevelLoad;
            }
        }

        string area = Area();
        areaSeconds.TryGetValue(area, out float spent);
        areaSeconds[area] = spent + Time.deltaTime;

        if (PlaytestLog.Events.Count == lastEventCount) return;
        CloseQuietStretch();
        lastEventCount = PlaytestLog.Events.Count;
        lastEventTime = Time.timeSinceLevelLoad;
    }

    private static string Area()
    {
        if (PortalGate.CurrentWorld != null) return PortalGate.CurrentWorld.Name;
        Transform player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
        return player != null && player.position.x < LabWallX ? "Lab" : "Shop front";
    }

    private void CloseQuietStretch()
    {
        float length = played - lastEventTime;
        if (length >= QuietSeconds)
            quiet.Add($"{PlaytestLog.Clock(lastEventTime)} for {Mathf.RoundToInt(length)} s, after \"{(PlaytestLog.Events.Count > 0 && lastEventCount > 0 ? PlaytestLog.Events[lastEventCount - 1].Detail : "start")}\"");
    }

    private void OnUnityLog(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        errors++;
        if (message == lastError) return;
        lastError = message;
        PlaytestLog.Note($"ERROR {message}");
        string where = stack?.Split('\n').FirstOrDefault(line => line.Contains("Assets/"));
        if (where != null) PlaytestLog.Note($"      {where.Trim()}");
    }

    private string Summarise()
    {
        var text = new StringBuilder("SUMMARY\n");
        text.AppendLine($"Played {PlaytestLog.Clock(played)}. " +
            string.Join(", ", areaSeconds.OrderByDescending(area => area.Value).Select(area => $"{area.Key} {PlaytestLog.Clock(area.Value)}")) + ".");
        if (PlaytestLog.Events.Any(entry => entry.Kind == "Problem")) List("PROBLEMS", "Problem", withTimes: true);
        List("Formulas brewed", "Brewed", withTimes: true);
        List("Brews that matched nothing", "No match", withTimes: true);
        List("Customers", "Customer", withTimes: true);
        List("Picked in the worlds", "Picked", withTimes: false);
        List("Portal trips", "Portal", withTimes: false);
        List("Potions drunk", "Drank", withTimes: false);
        List("Oven timing checks", "Check", withTimes: false);
        List("Enchantments applied", "Enchantment", withTimes: true);
        List("Station use", "Station", withTimes: false, nameOnly: true);

        IEnumerable<string> unused = StationGuide.All.Where(station => !StationGuide.IsLearned(station.Id)).Select(station => station.Name);
        text.AppendLine($"Stations never tried on this save: {Join(unused)}");
        text.AppendLine($"Quiet stretches over {QuietSeconds:0} s: {Join(quiet)}");
        text.AppendLine(frames > 0
            ? $"Frame rate: {frames / Mathf.Max(frameSeconds, .001f):0} fps on average. Slowest frame {worstFrame * 1000f:0} ms at {PlaytestLog.Clock(worstAt)}."
            : "Frame rate: too short to measure.");
        text.Append($"Errors: {errors}");
        return text.ToString();

        void List(string title, string kind, bool withTimes, bool nameOnly = false)
        {
            PlaytestLog.Entry[] found = PlaytestLog.Events.Where(entry => entry.Kind == kind).ToArray();
            text.Append($"{title} ({found.Length}): ");
            text.AppendLine(withTimes
                ? Join(found.Select(entry => $"{entry.Detail} at {PlaytestLog.Clock(entry.Time)}"))
                : Join(found.GroupBy(entry => nameOnly ? entry.Detail.Split(':')[0] : entry.Detail).Select(group => group.Count() > 1 ? $"{group.Key} x{group.Count()}" : group.Key)));
        }
    }

    private static string Join(IEnumerable<string> items)
    {
        string joined = string.Join("; ", items);
        return joined.Length > 0 ? joined : "none";
    }
}
