using System;
using UnityEngine;
using UnityEngine.UI;

public class RankProgressBar : MonoBehaviour
{
    private static readonly string[] DivisionLabels = { "", "I", "II", "III", "IV" };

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
    [SerializeField] private Text divisionLabel;
    [SerializeField] private Text scoreLabel;
    [SerializeField] private RankStyle[] styles;

    private ScoreRank? displayedRank;
    private int displayedDivision;
    private int displayedPoints;

    internal static string GetDivisionLabel(int division) => DivisionLabels[division];

    internal string FormatScore(ScoreRank rank, int points, int division = 0)
    {
        string rankName = styles[(int)rank].name;
        if (division != 0) rankName += $" {GetDivisionLabel(division)}";
        return $"{rankName}  ·  {points} LP";
    }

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
        var (rank, division, points, barFill) = game.GetRankProgress();
        slider.SetValueWithoutNotify(barFill);

        bool rankChanged = displayedRank != rank;
        bool divisionChanged = displayedDivision != division;
        if (rankChanged)
        {
            displayedRank = rank;
            fill.color = styles[(int)rank].color;
            SetRankBadge(rank, badge);
        }

        if (rankChanged || divisionChanged)
        {
            displayedDivision = division;
            divisionLabel.text = GetDivisionLabel(division);
        }

        if (rankChanged || divisionChanged || displayedPoints != points)
        {
            displayedPoints = points;
            scoreLabel.text = FormatScore(rank, points, division);
        }
    }
}
