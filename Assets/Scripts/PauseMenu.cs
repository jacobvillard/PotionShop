using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Scene-owned pause/settings controller. Assign your UI in the Inspector.</summary>
public class PauseMenu : SettingsMenu
{
    public static PauseMenu Instance { get; private set; }
    public static event Action<bool> PauseStateChanged;

    [Header("Menu roots")]
    [SerializeField] private GameObject pauseMenuRoot;
    [SerializeField] private GameObject mainPanel;

    [Tooltip("Optional popups/windows that should be closed whenever the pause menu closes.")]
    [SerializeField] private List<GameObject> nonMenuWindows = new List<GameObject>();

    [Header("Buttons - optional")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button audioButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button graphicsButton;
    [SerializeField] private Button backButton;
    [SerializeField] private Button quitButton;

    [Header("Pause button audio")]
    [SerializeField] private AudioClip pauseButtonHoverSound;
    [SerializeField] private AudioClip pauseButtonClickSound;
    [SerializeField, Range(0f, 1f)] private float pauseButtonHoverVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float pauseButtonClickVolume = 0.65f;

    [Header("Automatic rigidbody saves")]
    [SerializeField] private bool loadRigidbodyStateOnStart = true;
    [SerializeField] private bool autosaveWhenPaused = true;
    [SerializeField] private bool autosaveOnApplicationQuit = true;

    private const string RigidbodySaveFileName = "rigidbodies.save";
    private bool open;
    private bool externalMenuCursorActive;
    private bool stationCursorActive;
    private static string RigidbodySavePath => Path.Combine(Application.persistentDataPath, RigidbodySaveFileName);

    public static bool HasRigidbodySave() => File.Exists(RigidbodySavePath);

    public static void ClearRigidbodySave()
    {
        if (File.Exists(RigidbodySavePath))
            File.Delete(RigidbodySavePath);
    }

    private void Awake()
    {
        Instance = this;
    }

    protected override void Start()
    {
        base.Start();
        WireUiEvents();
        AddPauseButtonHoverComponents();
        if (mainPanel != null) mainPanel.SetActive(true);
        ShowSettingsPage(null);
        if (pauseMenuRoot != null) pauseMenuRoot.SetActive(false);
        if (loadRigidbodyStateOnStart) LoadRigidbodies();
        PotiondexController.CreateForScene(gameObject.scene);
        gameObject.AddComponent<ShopMenus>().Initialize(this);
    }

    protected override void Update()
    {
        if (!externalMenuCursorActive &&
            !stationCursorActive &&
            !SkillCheck.BlocksPause &&
            !MortarStation.BlocksPause &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (!CancelRebind()) TogglePause();
            return;
        }
        base.Update();
    }

    private void LateUpdate()
    {
        // A navigation button or a UI transition must never unpause or hide the
        // pause root while this controller still considers the menu open.
        if (!open)
        {
            if (!externalMenuCursorActive && !stationCursorActive)
            {
                // UI/EventSystem processing can release the cursor after Escape was
                // handled, so apply the gameplay cursor state at the end of frame.
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            return;
        }

        Time.timeScale = 0f;
        if (pauseMenuRoot != null && !pauseMenuRoot.activeSelf)
            pauseMenuRoot.SetActive(true);
    }

    public bool IsOpen => open;
    internal bool HasExternalMenu => externalMenuCursorActive;
    public void TogglePause() => SetPaused(!open);
    public void Pause() => SetPaused(true);
    public void Resume() => SetPaused(false);

    /// <summary>
    /// Keeps the gameplay cursor released while using a world station (such as the mortar)
    /// without opening the pause UI or pausing Time.timeScale.
    /// </summary>
    public void SetStationCursorActive(bool active)
    {
        stationCursorActive = active;
        ApplyCursorState();
    }

    /// <summary>
    /// Keeps the gameplay cursor released for full-screen menus (such as the Potiondex)
    /// without opening the pause-menu UI or changing time scale.
    /// </summary>
    public void SetExternalMenuCursor(bool active)
    {
        externalMenuCursorActive = active;
        // The Potiondex is a full-screen menu: freeze gameplay without showing
        // the pause root. On close, only resume if PauseMenu itself is closed.
        Time.timeScale = active || open ? 0f : 1f;
        ApplyCursorState();
    }

    public void SetPaused(bool paused)
    {
        if (open == paused) return;
        if (paused && autosaveWhenPaused) SaveRigidbodies();

        open = paused;
        if (!open)
        {
            CloseNonMenuWindows();
            ShowSettingsPage(null);
        }
        Time.timeScale = open || externalMenuCursorActive ? 0f : 1f;
        ApplyCursorState();
        if (pauseMenuRoot != null) pauseMenuRoot.SetActive(open);
        PauseStateChanged?.Invoke(open);
    }

    private void ApplyCursorState()
    {
        bool showCursor = open || externalMenuCursorActive || stationCursorActive;
        MainMenuCursor menuCursor = GetComponent<MainMenuCursor>();
        if (menuCursor != null) menuCursor.SetCursorActive(showCursor);
        else
        {
            Cursor.lockState = showCursor ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = showCursor;
        }
    }

    public void OpenMain() => OpenSettingsPage(null);

    public void QuitToDesktop()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ReturnToMainMenu()
    {
        SetPaused(false);
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private void WireUiEvents()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (audioButton != null) audioButton.onClick.AddListener(OpenAudio);
        if (controlsButton != null) controlsButton.onClick.AddListener(OpenControls);
        if (graphicsButton != null) graphicsButton.onClick.AddListener(OpenGraphics);
        if (backButton != null) backButton.onClick.AddListener(ReturnToMainMenu);
        if (quitButton != null) quitButton.onClick.AddListener(QuitToDesktop);
    }

    private void AddPauseButtonHoverComponents()
    {
        foreach (Button button in new[] { resumeButton, audioButton, controlsButton, graphicsButton, backButton, interactRebindButton, useRebindButton, quitButton })
        {
            if (button == null) continue;
            PauseMenuButtonHover hover = button.GetComponent<PauseMenuButtonHover>();
            if (hover == null) hover = button.gameObject.AddComponent<PauseMenuButtonHover>();
            hover.ConfigureAudio(pauseButtonHoverSound, pauseButtonClickSound, pauseButtonHoverVolume, pauseButtonClickVolume);
        }
    }

    protected override void OpenSettingsPage(GameObject page)
    {
        SetPaused(true);
        base.OpenSettingsPage(page);
    }

    public void CloseNonMenuWindows()
    {
        foreach (GameObject window in nonMenuWindows)
            if (window != null)
                window.SetActive(false);
    }

    private void SaveRigidbodies()
    {
        RigidbodySaveFile save = new RigidbodySaveFile();
        foreach (Rigidbody body in FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude))
        {
            if (body.TryGetComponent<UncleNote>(out var will))
            {
                will.SavePose();
                continue;
            }

            save.bodies.Add(new RigidbodyState
            {
                sceneName = body.gameObject.scene.name,
                hierarchyPath = GetHierarchyPath(body.transform),
                position = body.position,
                rotation = body.rotation,
                velocity = body.linearVelocity,
                angularVelocity = body.angularVelocity,
                isKinematic = body.isKinematic,
                useGravity = body.useGravity
            });
        }
        File.WriteAllText(RigidbodySavePath, JsonUtility.ToJson(save, true));
    }

    private void LoadRigidbodies()
    {
        if (!File.Exists(RigidbodySavePath)) return;
        RigidbodySaveFile save = JsonUtility.FromJson<RigidbodySaveFile>(File.ReadAllText(RigidbodySavePath));
        if (save?.bodies == null) return;

        foreach (RigidbodyState state in save.bodies)
        {
            Transform target = FindTransform(state.sceneName, state.hierarchyPath);
            Rigidbody body = target != null ? target.GetComponent<Rigidbody>() : null;
            if (body == null || body.GetComponent<UncleNote>() != null) continue;
            body.isKinematic = state.isKinematic;
            body.useGravity = state.useGravity;
            body.position = state.position;
            body.rotation = state.rotation;
            body.linearVelocity = state.velocity;
            body.angularVelocity = state.angularVelocity;
        }
    }

    private static string GetHierarchyPath(Transform transform)
    {
        List<int> indices = new List<int>();
        for (Transform current = transform; current != null; current = current.parent) indices.Add(current.GetSiblingIndex());
        indices.Reverse();
        return string.Join("/", indices);
    }

    private static Transform FindTransform(string sceneName, string hierarchyPath)
    {
        Scene scene = SceneManager.GetSceneByName(sceneName);
        if (!scene.IsValid()) return null;
        string[] indices = hierarchyPath.Split('/');
        if (indices.Length == 0 || !int.TryParse(indices[0], out int rootIndex)) return null;
        GameObject[] roots = scene.GetRootGameObjects();
        if (rootIndex < 0 || rootIndex >= roots.Length) return null;

        Transform current = roots[rootIndex].transform;
        for (int i = 1; i < indices.Length; i++)
        {
            if (!int.TryParse(indices[i], out int childIndex) || childIndex < 0 || childIndex >= current.childCount) return null;
            current = current.GetChild(childIndex);
        }
        return current;
    }

    private void OnApplicationQuit() { if (autosaveOnApplicationQuit) SaveRigidbodies(); }
    private void OnDestroy() { if (Instance == this) Instance = null; }

    [Serializable] private class RigidbodySaveFile { public List<RigidbodyState> bodies = new List<RigidbodyState>(); }
    [Serializable] private class RigidbodyState
    {
        public string sceneName;
        public string hierarchyPath;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 velocity;
        public Vector3 angularVelocity;
        public bool isKinematic;
        public bool useGravity;
    }
}
