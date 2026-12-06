using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

/// <summary>Shared settings controls for the title screen and in-game pause menu.</summary>
public class SettingsMenu : MonoBehaviour
{
    [SerializeField] protected GameObject audioPanel;
    [SerializeField] protected GameObject controlsPanel;
    [SerializeField] protected GameObject graphicsPanel;

    [Header("Audio controls")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private Slider ambienceVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeValue;
    [SerializeField] private TMP_Text musicVolumeValue;
    [SerializeField] private TMP_Text sfxVolumeValue;
    [SerializeField] private TMP_Text ambienceVolumeValue;

    [Header("Control controls")]
    [SerializeField] private Slider mouseSensitivitySlider;
    [SerializeField] private TMP_Text interactBindingLabel;
    [SerializeField] private TMP_Text useBindingLabel;

    [Header("Graphics controls")]
    [SerializeField] private Toggle vSyncToggle;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown fullscreenModeDropdown;

    [SerializeField] protected Button interactRebindButton;
    [SerializeField] protected Button useRebindButton;

    private string awaitingBinding;
    private int bindingStartFrame;

    protected virtual void Start()
    {
        RefreshUiFromSettings();
        WireSettingsEvents();
    }

    protected virtual void Update()
    {
        if (awaitingBinding != null && Time.frameCount != bindingStartFrame)
            CaptureBinding();
    }

    public void OpenAudio() => OpenSettingsPage(audioPanel);
    public void OpenControls() => OpenSettingsPage(controlsPanel);
    public void OpenGraphics() => OpenSettingsPage(graphicsPanel);

    protected virtual void OpenSettingsPage(GameObject page) => ShowSettingsPage(page);

    protected void ShowSettingsPage(GameObject page)
    {
        CancelRebind();
        if (audioPanel != null) audioPanel.SetActive(page == audioPanel);
        if (controlsPanel != null) controlsPanel.SetActive(page == controlsPanel);
        if (graphicsPanel != null) graphicsPanel.SetActive(page == graphicsPanel);
    }

    protected virtual void OnDisable() => CancelRebind();

    protected bool CancelRebind()
    {
        if (awaitingBinding == null)
            return false;

        awaitingBinding = null;
        UpdateBindingLabels();
        return true;
    }

    public string InteractBinding => SettingsManager.Current != null ? SettingsManager.Current.interactKey : "E";
    public string UseBinding => SettingsManager.Current != null ? SettingsManager.Current.useBinding : "MouseLeft";
    public bool IsAwaitingBinding(string binding) => awaitingBinding == binding;
    public void BeginInteractRebind() => BeginRebind("Interact");
    public void BeginUseRebind() => BeginRebind("Use");
    public void ResetControlsToDefault()
    {
        SettingsManager.Current.interactKey = "E";
        SettingsManager.Current.useBinding = "MouseLeft";
        awaitingBinding = null;
        ApplyAndSaveSettings();
        UpdateBindingLabels();
    }

    public void SetMasterVolume(float value) { SettingsManager.Current.masterVolume = Mathf.Clamp01(value); ApplyAndSaveSettings(); RefreshAudioValueLabels(); }
    public void SetMusicVolume(float value) { SettingsManager.Current.musicVolume = Mathf.Clamp01(value); ApplyAndSaveSettings(); RefreshAudioValueLabels(); }
    public void SetSfxVolume(float value) { SettingsManager.Current.sfxVolume = Mathf.Clamp01(value); ApplyAndSaveSettings(); RefreshAudioValueLabels(); }
    public void SetAmbienceVolume(float value) { SettingsManager.Current.ambienceVolumeSlider = Mathf.Clamp01(value); ApplyAndSaveSettings(); RefreshAudioValueLabels(); }
    public void SetMouseSensitivity(float value) { SettingsManager.Current.mouseSensitivity = Mathf.Clamp(value, 0.01f, 0.5f); ApplyAndSaveSettings(); }
    public void SetVSync(bool value) { SettingsManager.Current.vSync = value; ApplyAndSaveSettings(); }
    public void SetQualityLevel(int value) { SettingsManager.Current.qualityLevel = Mathf.Clamp(value, 0, QualitySettings.names.Length - 1); ApplyAndSaveSettings(); }
    public void SetFullscreen(bool value) => SetFullscreenMode(value ? 1 : 0);
    public void SetFullscreenMode(int option)
    {
        // Dropdown order: Windowed, Borderless Fullscreen, Exclusive Fullscreen.
        SettingsManager.Current.fullscreenMode = option switch
        {
            1 => (int)FullScreenMode.FullScreenWindow,
            2 => (int)FullScreenMode.ExclusiveFullScreen,
            _ => (int)FullScreenMode.Windowed
        };
        ApplyAndSaveSettings();
        RefreshDisplayUi();
    }

    private void WireSettingsEvents()
    {
        if (interactRebindButton != null) interactRebindButton.onClick.AddListener(BeginInteractRebind);
        if (useRebindButton != null) useRebindButton.onClick.AddListener(BeginUseRebind);
        if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(SetSfxVolume);
        if (ambienceVolumeSlider != null) ambienceVolumeSlider.onValueChanged.AddListener(SetAmbienceVolume);
        if (mouseSensitivitySlider != null) mouseSensitivitySlider.onValueChanged.AddListener(SetMouseSensitivity);
        if (vSyncToggle != null) vSyncToggle.onValueChanged.AddListener(SetVSync);
        if (qualityDropdown != null) qualityDropdown.onValueChanged.AddListener(SetQualityLevel);
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        if (fullscreenModeDropdown != null) fullscreenModeDropdown.onValueChanged.AddListener(SetFullscreenMode);
    }

    private void RefreshUiFromSettings()
    {
        if (SettingsManager.Current == null) return;
        ConfigureSlider(masterVolumeSlider, 0f, 1f);
        ConfigureSlider(musicVolumeSlider, 0f, 1f);
        ConfigureSlider(sfxVolumeSlider, 0f, 1f);
        ConfigureSlider(ambienceVolumeSlider, 0f, 1f);
        ConfigureSlider(mouseSensitivitySlider, 0.01f, 0.5f);
        if (masterVolumeSlider != null) masterVolumeSlider.SetValueWithoutNotify(SettingsManager.Current.masterVolume);
        if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(SettingsManager.Current.musicVolume);
        if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(SettingsManager.Current.sfxVolume);
        if (ambienceVolumeSlider != null) ambienceVolumeSlider.SetValueWithoutNotify(SettingsManager.Current.ambienceVolumeSlider);
        if (mouseSensitivitySlider != null) mouseSensitivitySlider.SetValueWithoutNotify(SettingsManager.Current.mouseSensitivity);
        if (vSyncToggle != null) vSyncToggle.SetIsOnWithoutNotify(SettingsManager.Current.vSync);
        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();
            qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
            qualityDropdown.SetValueWithoutNotify(Mathf.Clamp(SettingsManager.Current.qualityLevel, 0, Mathf.Max(0, QualitySettings.names.Length - 1)));
        }
        RefreshDisplayUi();
        UpdateBindingLabels();
        RefreshAudioValueLabels();
    }

    private static void ConfigureSlider(Slider slider, float min, float max)
    {
        if (slider == null)
            return;

        slider.wholeNumbers = false;
        slider.minValue = min;
        slider.maxValue = max;
    }

    private void RefreshAudioValueLabels()
    {
        if (audioPanel == null || SettingsManager.Current == null) return;
        SetAudioValue(masterVolumeValue, SettingsManager.Current.masterVolume);
        SetAudioValue(musicVolumeValue, SettingsManager.Current.musicVolume);
        SetAudioValue(sfxVolumeValue, SettingsManager.Current.sfxVolume);
        SetAudioValue(ambienceVolumeValue, SettingsManager.Current.ambienceVolumeSlider);
    }

    private static void SetAudioValue(TMP_Text label, float value)
    {
        if (label != null)
            label.SetText("{0:0}%", Mathf.RoundToInt(value * 100f));
    }


    private void RefreshDisplayUi()
    {
        FullScreenMode mode = SettingsManager.Current.fullscreenMode < 0
            ? Screen.fullScreenMode
            : (FullScreenMode)SettingsManager.Current.fullscreenMode;
        bool fullscreen = mode != FullScreenMode.Windowed;
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
        if (fullscreenModeDropdown != null)
        {
            fullscreenModeDropdown.ClearOptions();
            fullscreenModeDropdown.AddOptions(new List<string> { "Windowed", "Borderless Fullscreen", "Exclusive Fullscreen" });
            int option = mode == FullScreenMode.ExclusiveFullScreen ? 2 : fullscreen ? 1 : 0;
            fullscreenModeDropdown.SetValueWithoutNotify(option);
        }
    }

    private void BeginRebind(string binding)
    {
        awaitingBinding = binding;
        bindingStartFrame = Time.frameCount;
        UpdateBindingLabels();
    }

    private void CaptureBinding()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CancelRebind();
            return;
        }

        if (awaitingBinding == "Use" && Mouse.current != null)
        {
            string mouseBinding = Mouse.current.leftButton.wasPressedThisFrame ? "MouseLeft"
                : Mouse.current.rightButton.wasPressedThisFrame ? "MouseRight"
                : Mouse.current.middleButton.wasPressedThisFrame ? "MouseMiddle" : null;
            if (mouseBinding != null)
            {
                SettingsManager.Current.useBinding = mouseBinding;
                CompleteRebind();
                return;
            }
        }
        if (Keyboard.current == null) return;

        foreach (KeyControl key in Keyboard.current.allKeys)
        {
            if (!key.wasPressedThisFrame) continue;
            string binding = key.keyCode.ToString();
            if (awaitingBinding == "Interact" && binding == SettingsManager.Current.useBinding) return;
            if (awaitingBinding == "Use" && binding == SettingsManager.Current.interactKey) return;
            if (awaitingBinding == "Interact") SettingsManager.Current.interactKey = binding;
            else SettingsManager.Current.useBinding = binding;
            CompleteRebind();
            return;
        }
    }

    private void CompleteRebind() { awaitingBinding = null; ApplyAndSaveSettings(); UpdateBindingLabels(); }

    private void UpdateBindingLabels()
    {
        if (interactBindingLabel != null) interactBindingLabel.text = awaitingBinding == "Interact" ? "Press a key..." : SettingsManager.Current.interactKey;
        if (useBindingLabel != null) useBindingLabel.text = awaitingBinding == "Use" ? "Press a key..." : SettingsManager.Current.useBinding;
    }

    private static void ApplyAndSaveSettings() { SettingsManager.Apply(); SettingsManager.Save(); }

}
