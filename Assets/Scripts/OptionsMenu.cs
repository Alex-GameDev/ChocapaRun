using System;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public sealed class OptionsMenu : MonoBehaviour
{
    [Serializable]
    private struct VolumeControl
    {
        public Slider slider;
        public Text valueLabel;
    }

    private const int DefaultVolume = 5;
    private const int MaximumVolume = 10;
    private const string MusicVolume = "MusicVolume";
    private const string EffectsVolume = "EffectsVolume";
    private const string VoicesVolume = "VoicesVolume";

    [SerializeField] private AudioMixer mixer;
    [SerializeField] private VolumeControl music;
    [SerializeField] private VolumeControl effects;
    [SerializeField] private VolumeControl voices;
    [SerializeField] private Button backButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private string creditsUrl;

    private RectTransform panel;
    private RectTransform viewport;
    private bool settingsChanged;

    internal Button BackButton => backButton;

    private void Awake()
    {
        panel = (RectTransform)transform;
        viewport = (RectTransform)panel.parent;
        Bind(music, MusicVolume);
        Bind(effects, EffectsVolume);
        Bind(voices, VoicesVolume);
        creditsButton.onClick.AddListener(OpenCredits);
    }

    private void OnEnable()
    {
        Refresh(music, MusicVolume);
        Refresh(effects, EffectsVolume);
        Refresh(voices, VoicesVolume);
        creditsButton.interactable = TryGetCreditsUrl(out _);
        Navigation navigation = backButton.navigation;
        navigation.selectOnRight = creditsButton.interactable ? creditsButton : null;
        backButton.navigation = navigation;
        FitPanel();
    }

    private void LateUpdate() => FitPanel();

    private void OnDisable()
    {
        if (!settingsChanged) return;

        PlayerPrefs.Save();
        settingsChanged = false;
    }

    internal void FocusFirstControl() => music.slider.Select();

    internal void ApplySavedVolumes()
    {
        ApplyVolume(MusicVolume, GetVolume(MusicVolume));
        ApplyVolume(EffectsVolume, GetVolume(EffectsVolume));
        ApplyVolume(VoicesVolume, GetVolume(VoicesVolume));
    }

    private void Bind(VolumeControl control, string parameter)
    {
        control.slider.onValueChanged.AddListener(value =>
        {
            int level = Mathf.RoundToInt(value);
            control.valueLabel.text = level.ToString();
            ApplyVolume(parameter, level);
            PlayerPrefs.SetInt("Audio." + parameter, level);
            settingsChanged = true;
        });
    }

    private static void Refresh(VolumeControl control, string parameter)
    {
        int level = GetVolume(parameter);
        control.slider.SetValueWithoutNotify(level);
        control.valueLabel.text = level.ToString();
    }

    private static int GetVolume(string parameter) =>
        Mathf.Clamp(PlayerPrefs.GetInt("Audio." + parameter, DefaultVolume), 0, MaximumVolume);

    private void ApplyVolume(string parameter, int level)
    {
        float decibels = level == 0 ? -80f : 20f * Mathf.Log10(level / (float)MaximumVolume);
        mixer.SetFloat(parameter, decibels);
    }

    private void FitPanel()
    {
        Vector2 available = viewport.rect.size - new Vector2(48f, 48f);
        Vector2 size = panel.rect.size;
        float scale = Mathf.Clamp01(Mathf.Min(available.x / size.x, available.y / size.y));
        if (!Mathf.Approximately(panel.localScale.x, scale))
            panel.localScale = Vector3.one * scale;
    }

    private bool TryGetCreditsUrl(out Uri url) =>
        Uri.TryCreate(creditsUrl, UriKind.Absolute, out url) &&
        (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp);

    private void OpenCredits()
    {
        if (TryGetCreditsUrl(out Uri url)) Application.OpenURL(url.AbsoluteUri);
    }
}
