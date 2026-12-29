using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Game : MonoBehaviour
{
    private const int PointsPerDivision = 100;
    private const int DivisionsPerRank = 4;
    private const int MasterScore = ((int)ScoreRank.Master - (int)ScoreRank.Iron) * DivisionsPerRank * PointsPerDivision;
    private const int GrandmasterPoints = 500;
    private const int ChallengerPoints = 1000;

    [Header("Obstacle Trials")]
    [SerializeField] private ObstacleTrial[] obstacleTrials = Array.Empty<ObstacleTrial>();

    [Header("Run Menus")]
    [SerializeField] private Player player;
    [SerializeField] private CanvasGroup gameOverMenu;
    [SerializeField] private RankProgressBar rankProgressBar;
    [SerializeField] private Image resultRankBadge;
    [SerializeField] private Text resultDivisionLabel;
    [SerializeField] private Text resultScoreLabel;
    [SerializeField] private Text resultDistanceLabel;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private CanvasGroup pauseMenu;
    [SerializeField] private Button openPauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button pauseMainMenuButton;
    [SerializeField] private PauseOptionsMenu pauseOptions;

    [Header("UGS Leaderboards")]
    [SerializeField] private LeaderboardSettings leaderboardSettings;

    [Header("Soundtrack")]
    [SerializeField] private AudioSource soundtrackSource;
    [SerializeField] private AudioClip[] soundtrack = Array.Empty<AudioClip>();

    [Header("Sound Effects")]
    [SerializeField] private AudioMixerGroup effectsOutput;
    [SerializeField] private AudioMixerGroup voicesOutput;

    [Header("Damage Feedback")]
    [SerializeField] private AudioClip[] hitClips = Array.Empty<AudioClip>();
    [SerializeField, Min(0f)] private float hitFreezeDuration = 0.08f;

    [Header("Mojito")]
    [SerializeField, Range(0.05f, 1f)] private float mojitoSpeedMultiplier = 0.7f;
    [SerializeField, Min(0.1f)] private float mojitoDuration = 5f;
    [SerializeField] private UniversalAdditionalCameraData runCamera;
    [SerializeField] private Volume mojitoVolume;
    [SerializeField] private MojitoTimerIndicator mojitoIndicator;

    [Header("Coins")]
    [SerializeField, Min(1)] private int CoinScore = 10;
    [SerializeField] private AudioClip coinClip;
    [SerializeField, Range(0f, 1f)] private float coinVolumeScale = 0.05f;

    private InputAction pauseAction;
    private CanvasGroup activeMenu;
    private float baseTimeScale;
    private float baseFixedDeltaTime;
    private float soundtrackPitch;
    private float effectsPitch;
    private bool basePostProcessing;
    private AsyncOperation sceneLoad;
    private AudioSource effectsAudio;
    private AudioSource voicesAudio;
    private AudioSource mustangAudio;
    private Coroutine hitFreeze;
    private float mojitoTimeRemaining;
    private float mojitoTotalTime;
    private float activeMojitoMultiplier = 1f;
    private float mustangTimeRemaining;
    private float mustangSpeedMultiplier;
    private float mustangFadeDuration;
    private OnlineLeaderboard leaderboard;
    private LeaderboardMenu leaderboardMenu;

    private AudioSource BackgroundMusic => mustangTimeRemaining > 0f && mustangAudio.clip != null
        ? mustangAudio
        : soundtrackSource;

    public int Score { get; private set; }
    internal double DistanceTraveled { get; private set; }
    internal bool IsRunSuspended => activeMenu is not null || hitFreeze != null;
    internal IReadOnlyList<ObstacleTrial> ObstacleTrials => obstacleTrials;
    internal float PlayerHealthFraction => (float)player.CurrentHealth / Player.MaxHealth;

    internal (ScoreRank Rank, int Division, int Points, float BarFill) GetRankProgress()
    {
        if (Score == 0) return (ScoreRank.Unranked, 0, 0, 0f);

        if (Score >= MasterScore)
        {
            int points = Score - MasterScore;
            if (points >= ChallengerPoints) return (ScoreRank.Challenger, 0, points, 1f);

            ScoreRank rank = points >= GrandmasterPoints ? ScoreRank.Grandmaster : ScoreRank.Master;
            return (rank, 0, points, points / (float)ChallengerPoints);
        }

        int completedDivisions = Score / PointsPerDivision;
        var dividedRank = (ScoreRank)((int)ScoreRank.Iron + completedDivisions / DivisionsPerRank);
        int division = DivisionsPerRank - completedDivisions % DivisionsPerRank;
        int divisionPoints = Score % PointsPerDivision;
        return (dividedRank, division, divisionPoints, divisionPoints / (float)PointsPerDivision);
    }

    private void Awake()
    {
        baseTimeScale = Time.timeScale;
        baseFixedDeltaTime = Time.fixedDeltaTime;
        if (runCamera != null) basePostProcessing = runCamera.renderPostProcessing;
        if (soundtrackSource != null) soundtrackPitch = soundtrackSource.pitch;

        effectsAudio = gameObject.AddComponent<AudioSource>();
        effectsAudio.playOnAwake = false;
        effectsAudio.spatialBlend = 0f;
        effectsAudio.outputAudioMixerGroup = effectsOutput;
        effectsPitch = effectsAudio.pitch;

        voicesAudio = gameObject.AddComponent<AudioSource>();
        voicesAudio.playOnAwake = false;
        voicesAudio.spatialBlend = 0f;
        voicesAudio.outputAudioMixerGroup = voicesOutput;

        mustangAudio = gameObject.AddComponent<AudioSource>();
        mustangAudio.playOnAwake = false;
        mustangAudio.spatialBlend = 0f;
        mustangAudio.loop = true;
        if (soundtrackSource != null)
            mustangAudio.outputAudioMixerGroup = soundtrackSource.outputAudioMixerGroup;

        pauseAction = new InputAction("Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Gamepad>/start");
        pauseAction.performed += OnPausePressed;

        player.Damaged += OnPlayerDamaged;
        player.ScorePenaltyIncurred += OnScorePenaltyIncurred;
        player.CoinCollected += OnCoinCollected;
        player.MojitoCollected += OnMojitoCollected;
        player.SteeringWheelCollected += OnSteeringWheelCollected;
        leaderboard = leaderboardSettings.CreateClient();
        leaderboardMenu = new LeaderboardMenu(leaderboard, restartButton, mainMenuButton, OpenLeaderboard);
        restartButton.onClick.AddListener(Restart);
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        openPauseButton.onClick.AddListener(TogglePause);
        resumeButton.onClick.AddListener(Resume);
        pauseRestartButton.onClick.AddListener(Restart);
        pauseMainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    private void OnEnable()
    {
        pauseAction.Enable();
        ApplyRunTimeScale(IsRunSuspended);
        if (!IsRunSuspended) BackgroundMusic?.UnPause();
    }

    private void OnDisable()
    {
        pauseAction.Disable();
        if (hitFreeze != null)
        {
            StopCoroutine(hitFreeze);
            EndHitFreeze();
        }

        ClearMojito();
        ClearMustang();
        ApplyRunTimeScale(false);
    }

    private void Start()
    {
        pauseOptions.Options.ApplySavedVolumes();
        AudioClip[] tracks = Array.FindAll(soundtrack, clip => clip != null);
        if (tracks.Length == 0) return;

        soundtrackSource.playOnAwake = false;
        soundtrackSource.spatialBlend = 0f;
        soundtrackSource.loop = true;
        soundtrackSource.clip = tracks[UnityEngine.Random.Range(0, tracks.Length)];
        soundtrackSource.Play();
    }

    private void OnCoinCollected()
    {
        Score += CoinScore;
        if (coinClip != null) effectsAudio.PlayOneShot(coinClip, coinVolumeScale);
    }

    private void OnScorePenaltyIncurred(int penalty) => Score = Mathf.Max(0, Score - penalty);

    private void OnMojitoCollected()
    {
        if (!isActiveAndEnabled || IsRunSuspended || mustangTimeRemaining > 0f) return;

        mojitoTotalTime = Mathf.Max(0.1f, mojitoDuration);
        mojitoTimeRemaining = mojitoTotalTime;
        activeMojitoMultiplier = Mathf.Clamp(mojitoSpeedMultiplier, 0.05f, 1f);
        ApplyRunTimeScale(false);
        ApplyMojitoPresentation(true);
    }

    private void LateUpdate()
    {
        if (IsRunSuspended) return;

        float elapsed = Time.unscaledDeltaTime;
        if (mojitoTimeRemaining > 0f) UpdateMojito(elapsed);
        if (mustangTimeRemaining > 0f) UpdateMustang(elapsed);
    }

    private void UpdateMojito(float elapsed)
    {
        mojitoTimeRemaining = Mathf.Max(0f, mojitoTimeRemaining - elapsed);
        if (mojitoTimeRemaining == 0f)
        {
            ClearMojito();
            ApplyRunTimeScale(false);
        }
        else if (mojitoIndicator != null)
        {
            mojitoIndicator.SetRemaining(mojitoTimeRemaining / mojitoTotalTime);
        }
    }

    private void ApplyRunTimeScale(bool suspended)
    {
        float speed = mustangTimeRemaining > 0f ? mustangSpeedMultiplier : activeMojitoMultiplier;
        Time.timeScale = suspended ? 0f : baseTimeScale * speed;
        Time.fixedDeltaTime = baseFixedDeltaTime * speed;
    }

    private void ClearMojito()
    {
        mojitoTimeRemaining = 0f;
        activeMojitoMultiplier = 1f;
        ApplyMojitoPresentation(false);
    }

    private void ApplyMojitoPresentation(bool active)
    {
        if (soundtrackSource != null) soundtrackSource.pitch = soundtrackPitch * activeMojitoMultiplier;
        if (effectsAudio != null) effectsAudio.pitch = effectsPitch * activeMojitoMultiplier;
        if (runCamera != null) runCamera.renderPostProcessing = active || basePostProcessing;
        if (mojitoVolume != null) mojitoVolume.weight = active ? 1f : 0f;
        if (mojitoIndicator != null)
        {
            if (active) mojitoIndicator.SetRemaining(1f);
            mojitoIndicator.gameObject.SetActive(active);
        }
    }

    private void OnSteeringWheelCollected(MustangPowerup powerup)
    {
        if (!isActiveAndEnabled || IsRunSuspended) return;

        if (mojitoTimeRemaining > 0f) ClearMojito();

        bool alreadyDriving = mustangTimeRemaining > 0f;
        mustangTimeRemaining = powerup.Duration;
        mustangSpeedMultiplier = powerup.SpeedMultiplier;
        mustangFadeDuration = powerup.FadeDuration;
        player.SetMustangActive(true);
        ApplyRunTimeScale(false);

        mustangAudio.volume = soundtrackSource != null ? soundtrackSource.volume : 1f;
        if (!alreadyDriving && powerup.Track != null)
        {
            soundtrackSource?.Pause();
            mustangAudio.clip = powerup.Track;
            mustangAudio.Play();
        }
    }

    private void UpdateMustang(float elapsed)
    {
        mustangTimeRemaining = Mathf.Max(0f, mustangTimeRemaining - elapsed);
        if (mustangTimeRemaining == 0f)
        {
            ClearMustang();
            ApplyRunTimeScale(false);
            soundtrackSource?.UnPause();
            return;
        }

        if (mustangFadeDuration > 0f && mustangAudio.clip != null)
        {
            float volume = soundtrackSource != null ? soundtrackSource.volume : 1f;
            mustangAudio.volume = volume * Mathf.Clamp01(mustangTimeRemaining / mustangFadeDuration);
        }
    }

    private void ClearMustang()
    {
        mustangTimeRemaining = 0f;
        if (mustangAudio != null)
        {
            mustangAudio.Stop();
            mustangAudio.clip = null;
        }
        if (player != null) player.SetMustangActive(false);
    }

    internal void RecordDistance(float distance) => DistanceTraveled += distance;

    private void OnPausePressed(InputAction.CallbackContext context) => TogglePause();

    private void TogglePause()
    {
        if (sceneLoad != null) return;

        if (activeMenu == gameOverMenu && leaderboardMenu.IsOpen)
        {
            leaderboardMenu.Close();
        }
        else if (activeMenu == pauseMenu)
        {
            if (!pauseOptions.TryHandlePause()) Resume();
        }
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
        ApplyRunTimeScale(false);
        BackgroundMusic?.UnPause();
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
        ApplyRunTimeScale(true);
        player.SetGameplayPaused(true);

        yield return new WaitForSecondsRealtime(hitFreezeDuration);

        EndHitFreeze();
        if (fatalHit) ShowDefeat();
    }

    private void EndHitFreeze()
    {
        hitFreeze = null;
        ApplyRunTimeScale(false);
        if (player != null && player.CurrentHealth > 0) player.SetGameplayPaused(false);
    }

    private void ShowDefeat()
    {
        if (activeMenu == gameOverMenu) return;

        ClearMojito();
        ClearMustang();
        var (rank, division, points, _) = GetRankProgress();
        rankProgressBar.SetRankBadge(rank, resultRankBadge);
        resultDivisionLabel.text = RankProgressBar.GetDivisionLabel(division);
        resultScoreLabel.text = rankProgressBar.FormatScore(rank, points);
        resultDistanceLabel.text = HealthBar.FormatDistance((long)DistanceTraveled);
        ShowMenu(gameOverMenu, restartButton);

        if (OnlineLeaderboard.PublishScores)
            leaderboardMenu.Submission = SubmitScoreAsync(Score, OnlineLeaderboard.PlayerName);

        Character character = Player.RunCharacter;
        AudioClip clip = character != null ? character.PickDefeatClip() : null;
        if (clip != null) voicesAudio.PlayOneShot(clip);
    }

    private void OpenLeaderboard()
    {
        if (activeMenu == gameOverMenu && sceneLoad == null) leaderboardMenu.Open();
    }

    private async Task SubmitScoreAsync(int score, string playerName)
    {
        Text status = leaderboardMenu.SubmissionStatus;
        if (!leaderboard.IsConfigured)
        {
            status.text = "La clasificación en línea no está configurada.";
            return;
        }

        status.text = "Enviando puntuación…";
        try
        {
            await leaderboard.SubmitAsync(score, playerName);
            if (status != null) status.text = "Puntuación enviada.";
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"No se pudo enviar la puntuación a UGS. {exception.Message}");
            if (status != null) status.text = "No se pudo enviar la puntuación.";
        }
    }

    private void ShowMenu(CanvasGroup menu, Button firstButton)
    {
        activeMenu = menu;
        ApplyRunTimeScale(true);
        player.SetGameplayPaused(true);
        if (menu == pauseMenu)
            BackgroundMusic?.Pause();
        else
        {
            soundtrackSource?.Stop();
            mustangAudio.Stop();
        }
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
        mustangAudio.Stop();
        activeMenu.interactable = false;
    }

    private void OnDestroy()
    {
        if (player != null)
        {
            player.Damaged -= OnPlayerDamaged;
            player.CoinCollected -= OnCoinCollected;
            player.MojitoCollected -= OnMojitoCollected;
            player.SteeringWheelCollected -= OnSteeringWheelCollected;
        }
        pauseAction.Dispose();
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
