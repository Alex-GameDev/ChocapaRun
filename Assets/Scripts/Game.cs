using System;
using UnityEngine;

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

    private double score = 0f;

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

    // Update is called once per frame
    void Update()
    {
        score += Time.deltaTime * passive_score_speed;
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
