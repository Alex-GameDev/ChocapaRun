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
    private int displayedScore;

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

        if (rankChanged || displayedScore != game.Score)
        {
            displayedScore = game.Score;
            scoreLabel.text = $"{style.name}  ·  {displayedScore} LP";
        }
    }
}
