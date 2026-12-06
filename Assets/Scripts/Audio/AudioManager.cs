using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [SerializeField] private AudioMixerGroup sfxMixerGroup;
    [SerializeField] private AudioMixerGroup ambMixerGroup;

    public AudioMixerGroup SfxMixerGroup => sfxMixerGroup;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        SetSfxMixerVolume(SettingsManager.Current?.sfxVolume ?? 1f);
        SetAmbienceMixerVolume(SettingsManager.Current?.ambienceVolumeSlider ?? 1f);
    }
    
    public void SetAmbienceMixerVolume(float volume)
    {
        if (ambMixerGroup == null)
            return;
        
        float dB = volume <= 0.0001f
            ? -80f
            : Mathf.Log10(volume) * 20f;

        ambMixerGroup.audioMixer.SetFloat("AmbienceVolume", dB);
    }

    public void SetSfxMixerVolume(float linearVolume)
    {
        if (sfxMixerGroup == null)
            return;

        float decibels = linearVolume > 0.0001f
            ? Mathf.Log10(linearVolume) * 20f
            : -80f;
        sfxMixerGroup.audioMixer.SetFloat("SFXVolume", decibels);
    }

    public void PlayOneShotAtLocation(
        AudioClip clip,
        Vector3 position,
        float volume = 1f,
        float spatialBlend = 1f)
    {
        if (clip == null)
            return;

        GameObject audioObject =
            new GameObject("OneShotAudio_" + clip.name);

        audioObject.transform.position = position;

        AudioSource source =
            audioObject.AddComponent<AudioSource>();

        source.clip = clip;
        source.outputAudioMixerGroup = sfxMixerGroup;
        source.volume = Mathf.Clamp01(volume);
        source.spatialBlend = spatialBlend;

        source.Play();

        Destroy(audioObject, clip.length + 0.1f);
    }
    
    public void PlayOneShot(
        AudioClip clip,
        float volume = 1f,
        float spatialBlend = 0f)
    {
        if (clip == null)
            return;

        GameObject audioObject =
            new GameObject("OneShotAudio_" + clip.name);

        DontDestroyOnLoad(audioObject);

        AudioSource source =
            audioObject.AddComponent<AudioSource>();

        source.clip = clip;
        source.outputAudioMixerGroup = sfxMixerGroup;
        source.volume = Mathf.Clamp01(volume);
        source.spatialBlend = spatialBlend;
        source.playOnAwake = false;

        source.Play();

        Destroy(audioObject, clip.length + 0.1f);
    }
}

/// <summary>Shared setup for world-space SFX loops routed through the SFX mixer.</summary>
public static class SfxAudio
{
    public static AudioSource CreateLoopSource(
        GameObject owner,
        AudioClip clip,
        float volume = 1f,
        float spatialBlend = 1f,
        float minDistance = 1f,
        float maxDistance = 20f)
    {
        if (owner == null || clip == null)
            return null;

        AudioSource source = owner.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.volume = Mathf.Clamp01(volume);
        source.spatialBlend = Mathf.Clamp01(spatialBlend);
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.outputAudioMixerGroup = AudioManager.Instance != null
            ? AudioManager.Instance.SfxMixerGroup
            : null;
        return source;
    }

    public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
    {
        if (clip == null)
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayOneShotAtLocation(clip, position, volume);
    }

    public static void RouteToSfxMixer(AudioSource source)
    {
        if (source != null && AudioManager.Instance != null)
            source.outputAudioMixerGroup = AudioManager.Instance.SfxMixerGroup;
    }
}
