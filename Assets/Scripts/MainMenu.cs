using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    private enum View { Intro, Menu, Characters, Leaderboard, Options }

    [SerializeField] private string gameScene = "Run";
    [SerializeField] private InputSystemUIInputModule uiInput;
    [SerializeField] private RectTransform logo;
    [SerializeField] private CanvasGroup startPrompt;
    [SerializeField] private RectTransform startPromptBar;
    [SerializeField, Min(0.01f)] private float slideDuration = 0.45f;
    [SerializeField] private CanvasGroup menuButtons;
    [SerializeField] private GameObject quitDialog;
    [SerializeField] private Button playButton;
    [SerializeField] private Button leaderboardButton;
    [SerializeField] private LeaderboardSettings leaderboardSettings;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button cancelQuitButton;
    [SerializeField] private Button confirmQuitButton;
    [SerializeField] private CharacterSelectionMenu characterSelection;
    [SerializeField] private CanvasGroup characterSelectionBackdrop;
    [SerializeField] private OptionsMenu optionsMenu;
    [SerializeField] private AudioSource backgroundMusic;
    [SerializeField] private SceneCurtain curtain;

    private CanvasGroup characterButtons;
    private CanvasGroup optionsPanel;
    private LeaderboardMenu leaderboardMenu;
    private RectTransform viewport;
    private Vector2 promptBarPosition;
    private IDisposable anyButtonListener;
    private View currentView;
    private bool startPressed;
    private bool sliding;
    private bool loadingGame;

    private void Awake()
    {
        viewport = (RectTransform)transform;
        promptBarPosition = startPromptBar.anchoredPosition;
        characterButtons = characterSelection.GetComponent<CanvasGroup>();
        optionsPanel = optionsMenu.GetComponent<CanvasGroup>();
        if (leaderboardButton == null) leaderboardButton = CreateLeaderboardButton();
        leaderboardMenu = new LeaderboardMenu(leaderboardSettings.CreateClient(), viewport, leaderboardButton,
            optionsMenu.GetComponent<Image>().color);
        playButton.onClick.AddListener(Play);
        leaderboardButton.onClick.AddListener(OpenLeaderboard);
        leaderboardMenu.BackButton.onClick.AddListener(ReturnToMenu);
        optionsButton.onClick.AddListener(OpenOptions);
        optionsMenu.BackButton.onClick.AddListener(ReturnToMenu);
        quitButton.onClick.AddListener(ShowQuitDialog);
        cancelQuitButton.onClick.AddListener(HideQuitDialog);
        confirmQuitButton.onClick.AddListener(Quit);
        characterSelection.BeginButton.onClick.AddListener(BeginRun);
        characterSelection.BackButton.onClick.AddListener(ReturnToMenu);
    }

    private Button CreateLeaderboardButton()
    {
        var optionsRect = (RectTransform)optionsButton.transform;
        var playRect = (RectTransform)playButton.transform;
        var quitRect = (RectTransform)quitButton.transform;
        float buttonStep = optionsRect.anchoredPosition.y - quitRect.anchoredPosition.y;
        Vector2 position = optionsRect.anchoredPosition + Vector2.up * buttonStep;
        playRect.anchoredPosition = position + Vector2.up * buttonStep;

        Button button = Instantiate(optionsButton, optionsRect.parent);
        button.name = "Leaderboard";
        button.transform.SetSiblingIndex(optionsRect.GetSiblingIndex());
        ((RectTransform)button.transform).anchoredPosition = position;
        button.GetComponentInChildren<Text>(true).text = "Ver puntuaciones";

        Navigation navigation = optionsButton.navigation;
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = playButton, selectOnDown = optionsButton,
            selectOnLeft = playButton, selectOnRight = optionsButton
        };
        navigation.selectOnUp = navigation.selectOnLeft = button;
        optionsButton.navigation = navigation;
        navigation = playButton.navigation;
        navigation.selectOnDown = navigation.selectOnRight = button;
        playButton.navigation = navigation;
        return button;
    }

    private void Start()
    {
        optionsMenu.ApplySavedVolumes();
        if (backgroundMusic != null) backgroundMusic.Play();
    }

    private void OnEnable()
    {
        anyButtonListener = InputSystem.onAnyButtonPress.Call(_ =>
        {
            if (currentView == View.Intro && !sliding) startPressed = true;
        });
    }

    private void OnDisable()
    {
        anyButtonListener?.Dispose();
        startPressed = false;
    }

    private void LateUpdate()
    {
        if (sliding || loadingGame) return;

        if (currentView == View.Intro)
        {
            if (!startPressed && !uiInput.leftClick.action.WasPressedThisFrame()) return;

            startPressed = false;
            StartCoroutine(SlideTo(View.Menu));
            return;
        }

        if (!uiInput.cancel.action.WasPressedThisFrame()) return;

        if (quitDialog.activeSelf)
            HideQuitDialog();
        else if (currentView == View.Characters || currentView == View.Options || currentView == View.Leaderboard)
            ReturnToMenu();
        else
            StartCoroutine(SlideTo(View.Intro));
    }

    private void Play() => StartCoroutine(SlideTo(View.Characters));

    private void OpenOptions() => StartCoroutine(SlideTo(View.Options));

    private void OpenLeaderboard() => StartCoroutine(SlideTo(View.Leaderboard));

    private void ReturnToMenu() => StartCoroutine(SlideTo(View.Menu));

    private IEnumerator SlideTo(View nextView)
    {
        if (sliding || loadingGame || nextView == currentView) yield break;

        sliding = true;
        MenuSlide.SetInput(menuButtons, false);
        MenuSlide.SetInput(characterButtons, false);
        MenuSlide.SetInput(optionsPanel, false);
        MenuSlide.SetInput(leaderboardMenu.Panel, false);
        EventSystem.current.SetSelectedGameObject(null);

        View previousView = currentView;
        if (previousView == View.Leaderboard) leaderboardMenu.CancelPageDisplay();
        RectTransform outgoing = GetView(currentView);
        RectTransform incoming = GetView(nextView);
        Vector2 outgoingPosition = outgoing.anchoredPosition;
        Vector2 incomingPosition = incoming.anchoredPosition;

        if (currentView == View.Characters || nextView == View.Characters)
        {
            bool enteringSelection = nextView == View.Characters;
            Vector2 exitSide = enteringSelection ? Vector2.right : Vector2.down;
            Vector2 entrySide = enteringSelection ? Vector2.down : Vector2.right;

            yield return MenuSlide.Animate(slideDuration, progress =>
            {
                outgoing.anchoredPosition = outgoingPosition + GetTravel(exitSide) * progress;
                if (!enteringSelection) characterSelectionBackdrop.alpha = 1f - progress;
            });
            outgoing.gameObject.SetActive(false);

            characterSelectionBackdrop.alpha = 0f;
            characterSelectionBackdrop.gameObject.SetActive(enteringSelection);
            ShowView(incoming, nextView, incomingPosition + GetTravel(entrySide));
            yield return MenuSlide.Animate(slideDuration, progress =>
            {
                incoming.anchoredPosition = incomingPosition + GetTravel(entrySide) * (1f - progress);
                if (enteringSelection) characterSelectionBackdrop.alpha = progress;
            });
        }
        else
        {
            bool returningToIntro = nextView == View.Intro;
            bool introTransition = currentView == View.Intro || returningToIntro;
            Vector2 exitSide = returningToIntro || previousView == View.Options || previousView == View.Leaderboard
                ? Vector2.down : Vector2.up;
            if (returningToIntro)
            {
                SetIntroPromptProgress(0f);
                SetIntroPromptActive(true);
            }

            ShowView(incoming, nextView, incomingPosition - GetTravel(exitSide));
            yield return MenuSlide.Animate(slideDuration, progress =>
            {
                Vector2 travel = GetTravel(exitSide);
                outgoing.anchoredPosition = outgoingPosition + travel * progress;
                incoming.anchoredPosition = incomingPosition - travel * (1f - progress);
                if (introTransition) SetIntroPromptProgress(returningToIntro ? progress : 1f - progress);
            });
            outgoing.gameObject.SetActive(false);
            if (currentView == View.Intro) SetIntroPromptActive(false);
        }

        outgoing.anchoredPosition = outgoingPosition;
        incoming.anchoredPosition = incomingPosition;
        currentView = nextView;
        sliding = false;

        switch (nextView)
        {
            case View.Menu:
                MenuSlide.SetInput(menuButtons, true);
                Button selectedButton = previousView switch
                {
                    View.Options => optionsButton,
                    View.Leaderboard => leaderboardButton,
                    _ => playButton
                };
                selectedButton.Select();
                break;
            case View.Characters:
                MenuSlide.SetInput(characterButtons, true);
                characterSelection.FocusSelection();
                break;
            case View.Options:
                MenuSlide.SetInput(optionsPanel, true);
                optionsMenu.FocusFirstControl();
                break;
            case View.Leaderboard:
                MenuSlide.SetInput(leaderboardMenu.Panel, true);
                leaderboardMenu.LoadFirstPage();
                break;
        }
    }

    private void SetIntroPromptProgress(float visibility)
    {
        startPrompt.alpha = visibility;
        startPromptBar.anchoredPosition = promptBarPosition + GetTravel(Vector2.left) * (1f - visibility);
    }

    private void SetIntroPromptActive(bool active)
    {
        startPromptBar.gameObject.SetActive(active);
        startPrompt.gameObject.SetActive(active);
    }

    private Vector2 GetTravel(Vector2 side) => Vector2.Scale(side, viewport.rect.size);

    private void ShowView(RectTransform view, View destination, Vector2 position)
    {
        view.anchoredPosition = position;
        view.gameObject.SetActive(true);
        if (destination == View.Characters) characterSelection.PrepareSelection();
    }

    private RectTransform GetView(View view) => view switch
    {
        View.Intro => logo,
        View.Menu => (RectTransform)menuButtons.transform,
        View.Characters => (RectTransform)characterSelection.transform,
        View.Leaderboard => (RectTransform)leaderboardMenu.Panel.transform,
        _ => (RectTransform)optionsMenu.transform
    };

    private void BeginRun()
    {
        CharacterSlot slot = characterSelection.SelectedSlot;
        if (slot == null || !curtain.TryLoadScene(gameScene)) return;

        Player.RunCharacter = slot.Character;
        loadingGame = true;
        MenuSlide.SetInput(characterButtons, false);
    }

    private void ShowQuitDialog()
    {
        menuButtons.interactable = false;
        quitDialog.SetActive(true);
        EventSystem.current.SetSelectedGameObject(cancelQuitButton.gameObject);
    }

    private void HideQuitDialog()
    {
        quitDialog.SetActive(false);
        menuButtons.interactable = true;
        EventSystem.current.SetSelectedGameObject(quitButton.gameObject);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
