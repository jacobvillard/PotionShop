using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Writes a readable log of every play session: what the player did and when, what failed, and a summary at the end.
/// In the Editor the files are in PlaytestLogs beside Assets. In a build they are in the persistent data folder.
/// </summary>
public static class PlaytestLog
{
    internal readonly struct Entry
    {
        internal readonly float Time;
        internal readonly string Kind, Detail;
        internal Entry(float time, string kind, string detail) { Time = time; Kind = kind; Detail = detail; }
    }

    private const int KeepFiles = 40;
    private static readonly List<Entry> Entries = new List<Entry>();
    private static StreamWriter writer;

    internal static IReadOnlyList<Entry> Events => Entries;
    internal static string CurrentFile { get; private set; }
    /// <summary>Set by the automated playtest so its sessions are easy to tell apart.</summary>
    internal static string SessionName = "Play session";

    public static string Folder => Application.isEditor
        ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "PlaytestLogs")
        : Path.Combine(Application.persistentDataPath, "PlaytestLogs");

    /// <summary>Adds one line. Kinds in use: Brewed, No match, Customer, Station, Picked, Portal, Enchantment, Drank, Learned, Check, Menu.</summary>
    public static void Event(string kind, string detail)
    {
        if (writer == null) return;
        var entry = new Entry(Time.timeSinceLevelLoad, kind, detail);
        Entries.Add(entry);
        writer.WriteLine($"{Clock(entry.Time)}  {kind,-12} {detail}");
    }

    internal static void Note(string line) => writer?.WriteLine($"{Clock(Time.timeSinceLevelLoad)}  {"",-12} {line}");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Listen()
    {
        writer?.Dispose();
        writer = null;
        SessionName = "Play session";
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) StartRecording();
    }

    // The Editor does not report the first scene as loaded when scene reload is off in Project Settings.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartRecording()
    {
        if (UnityEngine.Object.FindAnyObjectByType<PlayerController>() != null &&
            UnityEngine.Object.FindAnyObjectByType<PlaytestRecorder>() == null)
            new GameObject("Playtest recorder").AddComponent<PlaytestRecorder>();
    }

    internal static void Begin()
    {
        Entries.Clear();
        try
        {
            Directory.CreateDirectory(Folder);
            foreach (FileInfo old in new DirectoryInfo(Folder).GetFiles("*.log").OrderByDescending(file => file.CreationTimeUtc).Skip(KeepFiles - 1))
                old.Delete();
            CurrentFile = Path.Combine(Folder, $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.log");
            writer = new StreamWriter(CurrentFile, false, new UTF8Encoding(false)) { AutoFlush = true };
        }
        catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Playtest logging is off: {problem.Message}");
            writer = null;
            return;
        }

        writer.WriteLine($"{SessionName}, {DateTime.Now:d MMMM yyyy HH:mm}");
        writer.WriteLine($"Started with renown {ShopProgress.Renown}, {PotionCatalog.All.Count(look => PotiondexProgress.HasBrewed(look.Recipe))} formulas brewed, " +
            $"{EnchantmentCatalog.All.Count(item => item.IsApplied)} enchantments.");
        writer.WriteLine();
    }

    internal static void End(string summary)
    {
        if (writer == null) return;
        writer.WriteLine();
        writer.WriteLine(summary);
        writer.Dispose();
        writer = null;
    }

    internal static string Clock(float seconds) => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";
}
