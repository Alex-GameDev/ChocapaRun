using System;
using UnityEngine;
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

    [Header("Game Over")]
    [SerializeField] private Player player;
    [SerializeField] private GameObject gameOverMenu;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;

    private double score = 0f;
    private bool gameOver;
    private float previousTimeScale;
    private AsyncOperation sceneLoad;

    public double Score => score;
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

    private void Start()
    {
        player.HealthChanged += OnHealthChanged;
        restartButton.onClick.AddListener(Restart);
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
    }

    void Update()
    {
        if (!gameOver)
            score += Time.deltaTime * passive_score_speed;
    }

    private void OnHealthChanged(int health)
    {
        if (health > 0 || gameOver) return;

        gameOver = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        gameOverMenu.SetActive(true);
        restartButton.Select();
    }

    private void Restart() => LoadScene(gameObject.scene.name);
    private void ReturnToMainMenu() => LoadScene("MainMenu");

    private void LoadScene(string sceneName)
    {
        if (sceneLoad != null) return;

        sceneLoad = SceneManager.LoadSceneAsync(sceneName);
        restartButton.interactable = false;
        mainMenuButton.interactable = false;
    }

    private void OnDestroy()
    {
        if (player != null) player.HealthChanged -= OnHealthChanged;
        if (gameOver) Time.timeScale = previousTimeScale;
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
