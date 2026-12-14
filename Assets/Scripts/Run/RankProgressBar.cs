using System;
using UnityEngine;
using UnityEngine.UI;

public class RankProgressBar : MonoBehaviour
{
    [Serializable]
    private struct RankStyle
    {
        public string name;
        public Color color;
        public Sprite icon;
    }

    [SerializeField] private Game game;
    [SerializeField] private Slider slider;
    [SerializeField] private Image fill;
    [SerializeField] private Image badge;
    [SerializeField] private Text scoreLabel;
    [SerializeField] private RankStyle[] styles;

    private ScoreRank? displayedRank;
    private int displayedPoints;

    internal string FormatScore(ScoreRank rank, int points) => $"{styles[(int)rank].name}  ·  {points} LP";

    internal void SetRankBadge(ScoreRank rank, Image target)
    {
        RankStyle style = styles[(int)rank];
        target.color = style.color;
        target.sprite = style.icon;
    }

    private void OnEnable() => Refresh();
    private void LateUpdate() => Refresh();

    private void Refresh()
    {
        var (rank, points) = game.GetRankProgress();
        slider.SetValueWithoutNotify(points / (float)Game.PointsPerRank);

        bool rankChanged = displayedRank != rank;
        if (rankChanged)
        {
            displayedRank = rank;
            fill.color = styles[(int)rank].color;
            SetRankBadge(rank, badge);
        }

        if (rankChanged || displayedPoints != points)
        {
            displayedPoints = points;
            scoreLabel.text = FormatScore(rank, points);
        }
    }
}
