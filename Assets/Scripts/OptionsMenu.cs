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
    private Toggle publishScores;
    private InputField playerName;
    private bool settingsChanged;

    internal Button BackButton => backButton;

    private void Awake()
    {
        panel = (RectTransform)transform;
        viewport = (RectTransform)panel.parent;
        Bind(music, MusicVolume);
        Bind(effects, EffectsVolume);
        Bind(voices, VoicesVolume);
        BuildLeaderboardControls();
        creditsButton.onClick.AddListener(OpenCredits);
    }

    private void OnEnable()
    {
        Refresh(music, MusicVolume);
        Refresh(effects, EffectsVolume);
        Refresh(voices, VoicesVolume);
        publishScores.SetIsOnWithoutNotify(OnlineLeaderboard.PublishScores);
        playerName.SetTextWithoutNotify(OnlineLeaderboard.PlayerName);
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

    private void BuildLeaderboardControls()
    {
        Font font = backButton.GetComponentInChildren<Text>(true).font;
        LeaderboardMenu.CreateText(panel, font, "Clasificación en línea", 0, -89, 540, 40, 30, TextAnchor.MiddleLeft);

        var toggleRect = LeaderboardMenu.CreateRect(panel, "Publicar puntuaciones", 0, -136, 540, 44);
        var background = LeaderboardMenu.CreateRect(toggleRect, "Casilla", -250, 0, 34, 34).gameObject.AddComponent<Image>();
        background.color = new Color32(214, 225, 247, 255);
        var checkmark = LeaderboardMenu.CreateRect(toggleRect, "Marca", -250, 0, 20, 20).gameObject.AddComponent<Image>();
        checkmark.color = new Color32(29, 65, 111, 255);
        checkmark.raycastTarget = false;
        Text toggleLabel = LeaderboardMenu.CreateText(toggleRect, font, "Publicar mis puntuaciones", 20, 0, 480, 44, 25,
            TextAnchor.MiddleLeft);
        toggleLabel.raycastTarget = true;
        publishScores = toggleRect.gameObject.AddComponent<Toggle>();
        publishScores.targetGraphic = background;
        publishScores.graphic = checkmark;
        publishScores.onValueChanged.AddListener(value =>
        {
            OnlineLeaderboard.PublishScores = value;
            settingsChanged = true;
        });

        LeaderboardMenu.CreateText(panel, font, "Nombre público", -160, -185, 220, 42, 25, TextAnchor.MiddleLeft);
        var inputRect = LeaderboardMenu.CreateRect(panel, "Nombre público", 112, -185, 316, 44);
        var inputBackground = inputRect.gameObject.AddComponent<Image>();
        inputBackground.color = new Color32(73, 91, 124, 255);
        Text inputText = LeaderboardMenu.CreateText(inputRect, font, "", 0, 0, 292, 40, 25, TextAnchor.MiddleLeft);
        inputText.resizeTextForBestFit = false;
        playerName = inputRect.gameObject.AddComponent<InputField>();
        playerName.targetGraphic = inputBackground;
        playerName.textComponent = inputText;
        playerName.characterLimit = OnlineLeaderboard.NameLimit;
        playerName.onValueChanged.AddListener(value =>
        {
            OnlineLeaderboard.PlayerName = value;
            settingsChanged = true;
        });
        playerName.onEndEdit.AddListener(_ => playerName.SetTextWithoutNotify(OnlineLeaderboard.PlayerName));

        Navigation navigation = voices.slider.navigation;
        navigation.selectOnDown = publishScores;
        voices.slider.navigation = navigation;
        publishScores.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit, selectOnUp = voices.slider, selectOnDown = playerName
        };
        playerName.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit, selectOnUp = publishScores, selectOnDown = backButton
        };
        navigation = backButton.navigation;
        navigation.selectOnUp = playerName;
        backButton.navigation = navigation;
        navigation = creditsButton.navigation;
        navigation.selectOnUp = playerName;
        creditsButton.navigation = navigation;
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
