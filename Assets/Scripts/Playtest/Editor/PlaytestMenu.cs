using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs the automated playthrough on a fresh save and puts the real save back afterwards. The backup is a file in
/// Library, so it survives a crash and is restored the next time the Editor is in Edit Mode.
/// </summary>
[InitializeOnLoad]
public static class PlaytestMenu
{
    [Serializable]
    private sealed class Backup
    {
        public List<string> keys = new List<string>();
        public List<string> texts = new List<string>();
        public List<int> numbers = new List<int>();
        public List<bool> isText = new List<bool>();
    }

    private const string Menu = "Tools/Potion Shop/";
    private const string Running = "PotionShop.AutomatedPlaytest";
    private const string Mode = "PotionShop.AutomatedPlaytest.Mode";
    private const string Minutes = "PotionShop.AutomatedPlaytest.Minutes";
    private const string ScenePath = "Assets/Scenes/Scene.unity";
    private const string BackupPath = "Library/PlaytestSaveBackup.json";

    static PlaytestMenu()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
        EditorApplication.update += Watch;
        EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) Restore(); };
    }

    [MenuItem(Menu + "Run Automated Playtest (whole game)")]
    private static void RunAll() => Ask(0f);

    [MenuItem(Menu + "Run Automated Playtest (first 30 minutes)")]
    private static void RunOpening() => Ask(30f);

    [MenuItem(Menu + "Run Automated Playtest (worlds only)")]
    private static void RunWorlds() => Ask(0f, "worlds");

    [MenuItem(Menu + "Record Station Clips")]
    private static void Film() => Ask(0f, "film");

    [MenuItem(Menu + "Check Station Circles And Menus")]
    private static void Check() => Ask(0f, "check");

    [MenuItem(Menu + "Check The Ending")]
    private static void CheckEnding() => Ask(0f, "ending");

    [MenuItem(Menu + "Open Playtest Logs")]
    private static void OpenLogs()
    {
        Directory.CreateDirectory(PlaytestLog.Folder);
        EditorUtility.RevealInFinder(PlaytestLog.Folder + "/");
    }

    private static void Ask(float gameMinutes, string mode = "game")
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            Begin(gameMinutes, mode);
    }

    /// <summary>
    /// Starts from a script: "game", "worlds", "film", "check" or "ending". Zero minutes plays until nothing is left to do.
    /// Never opens a window, because nobody may be there to answer it.
    /// </summary>
    public static void Run(float gameMinutes, string mode = "game")
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save or discard the changes in the open scene first.");
        Begin(gameMinutes, mode);
    }

    private static void Begin(float gameMinutes, string mode)
    {
        EditorSceneManager.OpenScene(ScenePath);
        Save();
        PotiondexProgress.ClearAll();
        ShopProgress.Clear();
        SessionState.SetBool(Running, true);
        SessionState.SetFloat(Minutes, gameMinutes);
        SessionState.SetString(Mode, mode);
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayMode(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Running, false))
        {
            float minutes = SessionState.GetFloat(Minutes, 0f);
            AutomatedPlaythrough.StopAfterSeconds = minutes > 0f ? minutes * 60f : float.PositiveInfinity;
            PlaytestLog.Event("Note", "This is the automated playtest, not a person.");
            string mode = SessionState.GetString(Mode, "game");
            // Statics outlive a play session in this project, so clear what the last run left.
            AutomatedPlaythrough.IsDone = StationFilm.IsDone = StationCheck.IsDone = false;
            AutomatedPlaythrough.WorldsOnly = mode == "worlds";
            if (mode == "film") StationFilm.Begin();
            else if (mode == "check" || mode == "ending") StationCheck.Begin(mode == "ending");
            else AutomatedPlaythrough.Begin();
        }
        if (change != PlayModeStateChange.EnteredEditMode) return;
        SessionState.EraseBool(Running);
        Restore();
        AssetDatabase.Refresh();
    }

    private static void Watch()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Running, false) || !AutomatedPlaythrough.IsDone && !StationFilm.IsDone && !StationCheck.IsDone) return;
        SessionState.EraseBool(Running);
        Debug.Log($"Automated playtest finished. The log is {PlaytestLog.CurrentFile}");
        EditorApplication.ExitPlaymode();
    }

    private static IEnumerable<string> Keys() => ShopProgress.SaveKeys.Concat(PotiondexProgress.SaveKeys);

    private static void Save()
    {
        // An older backup is the real save. Never replace it with a play test's.
        if (File.Exists(BackupPath)) return;
        var backup = new Backup();
        foreach (string key in Keys().Where(PlayerPrefs.HasKey))
        {
            // PlayerPrefs does not say which type a key holds. Text read back as a number gives the default.
            bool text = PlayerPrefs.GetInt(key, int.MinValue) == int.MinValue;
            backup.keys.Add(key);
            backup.isText.Add(text);
            backup.texts.Add(text ? PlayerPrefs.GetString(key) : string.Empty);
            backup.numbers.Add(text ? 0 : PlayerPrefs.GetInt(key));
        }
        File.WriteAllText(BackupPath, JsonUtility.ToJson(backup, true));
    }

    private static void Restore()
    {
        if (!File.Exists(BackupPath)) return;
        var backup = JsonUtility.FromJson<Backup>(File.ReadAllText(BackupPath));
        foreach (string key in Keys()) PlayerPrefs.DeleteKey(key);
        for (int i = 0; i < backup.keys.Count; i++)
        {
            if (backup.isText[i]) PlayerPrefs.SetString(backup.keys[i], backup.texts[i]);
            else PlayerPrefs.SetInt(backup.keys[i], backup.numbers[i]);
        }
        PlayerPrefs.Save();
        PotiondexProgress.Reload();
        File.Delete(BackupPath);
        Debug.Log("Your save is back as it was before the automated playtest.");
    }
}
