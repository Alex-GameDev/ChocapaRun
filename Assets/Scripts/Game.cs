using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Game : MonoBehaviour
{
    [Header("Points")]
    [SerializeField] int iron_points = 100;
    [SerializeField] int bronze_points = 210;
    [SerializeField] int silver_points = 325;
    [SerializeField] int gold_points = 450;
    [SerializeField] int platinum_points = 600;
    [SerializeField] int emmerald_points = 780;
    [SerializeField] int diamond_points = 980;
    [SerializeField] int master_points = 1200;
    [SerializeField] int grandmaster_points = 1450;
    [SerializeField] int challenger_points = 2000;

    [SerializeField] double passive_score_speed = 10f;

    [Header("Run Menus")]
    [SerializeField] private Player player;
    [SerializeField] private CanvasGroup gameOverMenu;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private CanvasGroup pauseMenu;
    [SerializeField] private Button openPauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button pauseMainMenuButton;

    [Header("Soundtrack")]
    [SerializeField] private AudioSource soundtrackSource;
    [SerializeField] private AudioClip[] soundtrack = Array.Empty<AudioClip>();

    private readonly System.Random soundtrackRandom = new System.Random();
    private AudioClip[] playableTracks = Array.Empty<AudioClip>();
    private int currentTrackIndex = -1;

    private double score = 0f;
    private InputAction pauseAction;
    private CanvasGroup activeMenu;
    private float previousTimeScale;
    private AsyncOperation sceneLoad;

    public double Score => score;
    internal bool IsRunSuspended => activeMenu is not null;
    internal double PointsSinceChallenger => score - challenger_points;

    internal (ScoreRank Rank, float Progress) GetRankProgress()
    {
        ReadOnlySpan<int> thresholds = stackalloc int[]
        {
            iron_points, bronze_points, silver_points, gold_points, platinum_points,
            emmerald_points, diamond_points, master_points, grandmaster_points, challenger_points
        };

        int rank = thresholds.Length;
        while (rank > 0 && score < thresholds[rank - 1])
            rank--;

        if (rank == thresholds.Length) return (ScoreRank.Challenger, 1f);

        int start = rank == 0 ? 0 : thresholds[rank - 1];
        double span = (double)thresholds[rank] - start;
        float progress = span > 0 ? Mathf.Clamp01((float)((score - start) / span)) : 0f;
        return ((ScoreRank)rank, progress);
    }

    private void Awake()
    {
        pauseAction = new InputAction("Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Gamepad>/start");
        pauseAction.performed += OnPausePressed;

        player.HealthChanged += OnHealthChanged;
        restartButton.onClick.AddListener(Restart);
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        openPauseButton.onClick.AddListener(TogglePause);
        resumeButton.onClick.AddListener(Resume);
        pauseRestartButton.onClick.AddListener(Restart);
        pauseMainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void OnEnable() => pauseAction.Enable();
    private void OnDisable() => pauseAction.Disable();

    private void Start()
    {
        if (soundtrackSource == null) return;

        playableTracks = soundtrack.Where(clip => clip != null).Distinct().ToArray();
        if (playableTracks.Length == 0) return;

        soundtrackSource.playOnAwake = false;
        soundtrackSource.spatialBlend = 0f;
        soundtrackSource.loop = playableTracks.Length == 1;
        PlayNextTrack();
    }

    void Update()
    {
        if (IsRunSuspended) return;

        score += Time.deltaTime * passive_score_speed;

        if (playableTracks.Length > 1 && soundtrackSource != null &&
            soundtrackSource.isActiveAndEnabled && !soundtrackSource.isPlaying)
            PlayNextTrack();
    }

    private void PlayNextTrack()
    {
        if (currentTrackIndex < 0)
        {
            currentTrackIndex = soundtrackRandom.Next(playableTracks.Length);
        }
        else
        {
            int offset = soundtrackRandom.Next(1, playableTracks.Length);
            currentTrackIndex = (currentTrackIndex + offset) % playableTracks.Length;
        }

        soundtrackSource.clip = playableTracks[currentTrackIndex];
        soundtrackSource.Play();
    }

    private void OnPausePressed(InputAction.CallbackContext context) => TogglePause();

    private void TogglePause()
    {
        if (sceneLoad != null) return;

        if (activeMenu == pauseMenu)
            Resume();
        else if (!IsRunSuspended)
            ShowMenu(pauseMenu, resumeButton);
    }

    private void Resume()
    {
        if (activeMenu != pauseMenu || sceneLoad != null) return;

        activeMenu.gameObject.SetActive(false);
        activeMenu = null;
        openPauseButton.interactable = true;
        EventSystem.current.SetSelectedGameObject(null);
        player.SetGameplayPaused(false);
        Time.timeScale = previousTimeScale;
        soundtrackSource?.UnPause();
    }

    private void OnHealthChanged(int health)
    {
        if (health == 0 && !IsRunSuspended)
            ShowMenu(gameOverMenu, restartButton);
    }

    private void ShowMenu(CanvasGroup menu, Button firstButton)
    {
        activeMenu = menu;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        player.SetGameplayPaused(true);
        if (menu == pauseMenu)
            soundtrackSource?.Pause();
        else
            soundtrackSource?.Stop();
        openPauseButton.interactable = false;
        menu.gameObject.SetActive(true);
        firstButton.Select();
    }

    private void Restart() => LoadScene(gameObject.scene.name);
    private void ReturnToMainMenu() => LoadScene("MainMenu");

    private void LoadScene(string sceneName)
    {
        if (!IsRunSuspended || sceneLoad != null) return;

        sceneLoad = SceneManager.LoadSceneAsync(sceneName);
        soundtrackSource?.Stop();
        activeMenu.interactable = false;
    }

    private void OnDestroy()
    {
        if (player != null) player.HealthChanged -= OnHealthChanged;
        pauseAction.Dispose();
        if (IsRunSuspended) Time.timeScale = previousTimeScale;
    }
}

internal enum ScoreRank
{
    Unranked,
    Iron,
    Bronze,
    Silver,
    Gold,
    Platinum,
    Emerald,
    Diamond,
    Master,
    Grandmaster,
    Challenger
}
