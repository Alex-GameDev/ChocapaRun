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
    private double displayedValue;

    private void OnEnable() => Refresh();
    private void LateUpdate() => Refresh();

    private void Refresh()
    {
        var (rank, progress) = game.GetRankProgress();
        slider.SetValueWithoutNotify(progress);

        var style = styles[(int)rank];
        bool rankChanged = displayedRank != rank;
        if (rankChanged)
        {
            displayedRank = rank;
            fill.color = style.color;
            badge.color = style.color;
            badge.sprite = style.icon;
        }

        bool isFinalRank = rank == ScoreRank.Challenger;
        double value = isFinalRank ? Math.Floor(game.PointsSinceChallenger) : Mathf.RoundToInt(progress * 100f);
        if (rankChanged || displayedValue != value)
        {
            displayedValue = value;
            string unit = isFinalRank ? "pts" : "%";
            scoreLabel.text = $"{style.name}  ·  {value:0} {unit}";
        }
    }
}
