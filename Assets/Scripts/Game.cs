using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Game : MonoBehaviour
{
    internal const int PointsPerRank = 100;

    [Header("Run Menus")]
    [SerializeField] private Player player;
    [SerializeField] private CanvasGroup gameOverMenu;
    [SerializeField] private RankProgressBar rankProgressBar;
    [SerializeField] private Image resultRankBadge;
    [SerializeField] private Text resultScoreLabel;
    [SerializeField] private Text resultDistanceLabel;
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

    [Header("Damage Feedback")]
    [SerializeField] private AudioClip[] hitClips = Array.Empty<AudioClip>();
    [SerializeField, Min(0f)] private float hitFreezeDuration = 0.08f;

    private InputAction pauseAction;
    private CanvasGroup activeMenu;
    private float previousTimeScale;
    private AsyncOperation sceneLoad;
    private AudioSource effectsAudio;
    private Coroutine hitFreeze;

    public int Score { get; private set; }
    internal double DistanceTraveled { get; private set; }
    internal bool IsRunSuspended => activeMenu is not null || hitFreeze != null;

    internal (ScoreRank Rank, int Points) GetRankProgress()
    {
        int rank = Math.Min(Score / PointsPerRank, (int)ScoreRank.Challenger);
        int points = Math.Min(Score - rank * PointsPerRank, PointsPerRank);
        return ((ScoreRank)rank, points);
    }

    private void Awake()
    {
        effectsAudio = gameObject.AddComponent<AudioSource>();
        effectsAudio.playOnAwake = false;
        effectsAudio.spatialBlend = 0f;

        pauseAction = new InputAction("Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Gamepad>/start");
        pauseAction.performed += OnPausePressed;

        player.Damaged += OnPlayerDamaged;
        player.CoinCollected += OnCoinCollected;
        restartButton.onClick.AddListener(Restart);
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        openPauseButton.onClick.AddListener(TogglePause);
        resumeButton.onClick.AddListener(Resume);
        pauseRestartButton.onClick.AddListener(Restart);
        pauseMainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void OnEnable() => pauseAction.Enable();
    private void OnDisable()
    {
        pauseAction.Disable();
        if (hitFreeze == null) return;

        StopCoroutine(hitFreeze);
        EndHitFreeze();
    }

    private void Start()
    {
        AudioClip[] tracks = Array.FindAll(soundtrack, clip => clip != null);
        if (tracks.Length == 0) return;

        soundtrackSource.playOnAwake = false;
        soundtrackSource.spatialBlend = 0f;
        soundtrackSource.loop = true;
        soundtrackSource.clip = tracks[UnityEngine.Random.Range(0, tracks.Length)];
        soundtrackSource.Play();
    }

    private void OnCoinCollected() => Score++;

    internal void RecordDistance(float distance) => DistanceTraveled += distance;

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

    private void OnPlayerDamaged(int health)
    {
        if (!isActiveAndEnabled || IsRunSuspended) return;

        AudioClip[] clips = Array.FindAll(hitClips, clip => clip != null);
        if (clips.Length > 0)
            effectsAudio.PlayOneShot(clips[UnityEngine.Random.Range(0, clips.Length)]);

        if (hitFreezeDuration > 0f)
            hitFreeze = StartCoroutine(FreezeAfterHit(health == 0));
        else if (health == 0)
            ShowDefeat();
    }

    private IEnumerator FreezeAfterHit(bool fatalHit)
    {
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        player.SetGameplayPaused(true);

        yield return new WaitForSecondsRealtime(hitFreezeDuration);

        EndHitFreeze();
        if (fatalHit) ShowDefeat();
    }

    private void EndHitFreeze()
    {
        hitFreeze = null;
        Time.timeScale = previousTimeScale;
        if (player != null && player.CurrentHealth > 0) player.SetGameplayPaused(false);
    }

    private void ShowDefeat()
    {
        var (rank, points) = GetRankProgress();
        rankProgressBar.SetRankBadge(rank, resultRankBadge);
        resultScoreLabel.text = rankProgressBar.FormatScore(rank, points);
        resultDistanceLabel.text = HealthBar.FormatDistance((long)DistanceTraveled);
        ShowMenu(gameOverMenu, restartButton);

        Character character = Player.RunCharacter;
        AudioClip clip = character != null ? character.PickDefeatClip() : null;
        if (clip != null) effectsAudio.PlayOneShot(clip);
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
        if (activeMenu == null || sceneLoad != null) return;

        sceneLoad = SceneManager.LoadSceneAsync(sceneName);
        soundtrackSource?.Stop();
        activeMenu.interactable = false;
    }

    private void OnDestroy()
    {
        if (player != null)
        {
            player.Damaged -= OnPlayerDamaged;
            player.CoinCollected -= OnCoinCollected;
        }
        pauseAction.Dispose();
        if (activeMenu is not null) Time.timeScale = previousTimeScale;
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
